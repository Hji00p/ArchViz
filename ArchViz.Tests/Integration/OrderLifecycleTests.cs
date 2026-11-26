using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ArchViz.Application.Users;

namespace ArchViz.Tests.Integration;

/// <summary>
/// The main business flow over HTTP: order → scenes → estimate → work → render → review → close.
/// Each test builds its own users and order, so tests do not depend on each other.
/// </summary>
public sealed class OrderLifecycleTests : ApiTestBase
{
    private static readonly byte[] PngBytes =
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4, 5, 6, 7, 8];

    private static int _modelReady;

    /// <summary>Registers and activates the bundled ML model once per test run.</summary>
    private static async Task EnsureModelAsync()
    {
        if (Interlocked.Exchange(ref _modelReady, 1) == 1)
        {
            return;
        }

        var admin = await CreateUserAsync(Roles.Admin);
        var modelId = await CreatedIdAsync(admin.Client.PostAsJsonAsync("/api/admin/ml-models", new
        {
            version = $"test-{Guid.NewGuid():N}",
            trainedAt = DateTimeOffset.UtcNow,
            mae = 1.7,
            rmse = 2.19,
            modelPath = "Models/ArchVizHoursModel.zip"
        }));

        await ExpectAsync(
            await admin.Client.PostAsync($"/api/admin/ml-models/{modelId}/activate", null),
            HttpStatusCode.NoContent);
    }

    private sealed record Setup(
        TestUser Client, TestUser Manager, TestUser Visualizer, int OrderId, int SceneId, int RequirementsId);

    /// <summary>A claimed order with one scene that has requirements and an assigned visualizer.</summary>
    private static async Task<Setup> PlannedSceneAsync()
    {
        var client = await CreateUserAsync();
        var manager = await CreateUserAsync(Roles.Manager);
        var visualizer = await CreateUserAsync(Roles.Visualizer);

        var orderId = await CreatedIdAsync(client.Client.PostAsJsonAsync("/api/orders",
            new { title = "Apartment", description = "Kitchen and living room" }));

        await ExpectAsync(await manager.Client.PostAsync($"/api/orders/{orderId}/claim", null), HttpStatusCode.NoContent);
        var (sceneId, requirementsId) = await AddSceneAsync(manager, visualizer, orderId, "Kitchen");

        return new Setup(client, manager, visualizer, orderId, sceneId, requirementsId);
    }

    private static async Task<(int SceneId, int RequirementsId)> AddSceneAsync(
        TestUser manager, TestUser visualizer, int orderId, string name)
    {
        var sceneId = await CreatedIdAsync(manager.Client.PostAsJsonAsync($"/api/orders/{orderId}/scenes", new { name }));
        var requirementsId = await CreatedIdAsync(manager.Client.PostAsJsonAsync(
            $"/api/orders/{orderId}/scenes/{sceneId}/requirements", new { requirements = $"{name}: modern style, 3 views" }));
        await CreatedIdAsync(manager.Client.PostAsJsonAsync(
            $"/api/orders/{orderId}/scenes/{sceneId}/assignments", new { visualizerId = visualizer.Id }));

        return (sceneId, requirementsId);
    }

    /// <summary>Assessment, saved prediction, approved plan, and started work.</summary>
    private static async Task StartWorkAsync(Setup setup)
    {
        await EnsureModelAsync();
        await SubmitAssessmentAsync(setup.Visualizer, setup.SceneId, setup.RequirementsId);

        var predictionId = (await ReadAsync(await setup.Manager.Client.PostAsync(ScenePath(setup, "predictions"), null)))
            .GetProperty("id").GetInt32();
        await CreatedIdAsync(setup.Manager.Client.PostAsJsonAsync(ScenePath(setup, "plan-approvals"),
            new { predictionId, approvedHours = 20m, adjustmentReason = "Client wants extra detail" }));

        await ExpectAsync(
            await setup.Visualizer.Client.PostAsync($"/api/scenes/mine/{setup.SceneId}/start", null),
            HttpStatusCode.NoContent);
    }

    private static Task<int> SubmitAssessmentAsync(TestUser visualizer, int sceneId, int requirementsId) =>
        CreatedIdAsync(visualizer.Client.PostAsJsonAsync($"/api/scenes/mine/{sceneId}/assessments", new
        {
            requirementsRevisionId = requirementsId,
            viewsCount = 2,
            modelingComplexity = 3,
            customModelingRatio = 0.5m,
            materialsComplexity = 2,
            lightingComplexity = 3,
            postProcessingComplexity = 2
        }));

    private static Task<int> UploadRenderAsync(Setup setup) =>
        CreatedIdAsync(setup.Visualizer.Client.PostAsync(
            $"/api/orders/{setup.OrderId}/scenes/{setup.SceneId}/renders", RenderForm()));

    private static string ScenePath(Setup setup, string suffix) =>
        $"/api/orders/{setup.OrderId}/scenes/{setup.SceneId}/{suffix}";

    private static string RenderPath(Setup setup, int renderId, string suffix = "") =>
        $"/api/orders/{setup.OrderId}/scenes/{setup.SceneId}/renders/{renderId}{suffix}";

    private static async Task<string> SceneStatusAsync(Setup setup, int? sceneId = null)
    {
        var scenes = await ReadAsync(await setup.Manager.Client.GetAsync($"/api/orders/{setup.OrderId}/scenes"));
        return Items(scenes)
            .Single(scene => scene.GetProperty("id").GetInt32() == (sceneId ?? setup.SceneId))
            .GetProperty("status").GetString()!;
    }

    /// <summary>Lists may be plain arrays or paged objects with "items".</summary>
    private static IEnumerable<JsonElement> Items(JsonElement element) =>
        element.ValueKind == JsonValueKind.Array
            ? element.EnumerateArray()
            : element.GetProperty("items").EnumerateArray();

    [Test]
    public async Task Full_cycle_from_order_to_completion()
    {
        var setup = await PlannedSceneAsync();
        var (secondSceneId, _) = await AddSceneAsync(setup.Manager, setup.Visualizer, setup.OrderId, "Living room");
        await EnsureModelAsync();

        // The visualizer sees both assigned scenes and the current requirements.
        var mine = await ReadAsync(await setup.Visualizer.Client.GetAsync("/api/scenes/mine"));
        Assert.That(Items(mine).Count(), Is.EqualTo(2));
        await ExpectAsync(
            await setup.Visualizer.Client.GetAsync($"/api/scenes/mine/{setup.SceneId}/requirements"),
            HttpStatusCode.OK);

        // Assessment moves the scene to plan approval.
        await SubmitAssessmentAsync(setup.Visualizer, setup.SceneId, setup.RequirementsId);
        Assert.That(await SceneStatusAsync(setup), Is.EqualTo("AwaitingPlanApproval"));

        // Saving the prediction twice returns the same saved prediction.
        var first = await setup.Manager.Client.PostAsync(ScenePath(setup, "predictions"), null);
        await ExpectAsync(first, HttpStatusCode.OK);
        var second = await setup.Manager.Client.PostAsync(ScenePath(setup, "predictions"), null);
        var prediction = await ReadAsync(first);
        var predictionId = prediction.GetProperty("id").GetInt32();
        var secondId = (await ReadAsync(second)).GetProperty("id").GetInt32();
        Assert.Multiple(() =>
        {
            Assert.That(secondId, Is.EqualTo(predictionId));
            Assert.That(prediction.GetProperty("predictedHours").GetDecimal(), Is.GreaterThan(0));
        });

        // Changed hours need a reason.
        var predicted = prediction.GetProperty("predictedHours").GetDecimal();
        await ExpectAsync(
            await setup.Manager.Client.PostAsJsonAsync(ScenePath(setup, "plan-approvals"),
                new { predictionId, approvedHours = predicted + 5 }),
            HttpStatusCode.BadRequest);
        await CreatedIdAsync(setup.Manager.Client.PostAsJsonAsync(ScenePath(setup, "plan-approvals"),
            new { predictionId, approvedHours = predicted + 5, adjustmentReason = "Extra views" }));
        Assert.That(await SceneStatusAsync(setup), Is.EqualTo("Ready"));

        // Start once; the order moves to InProgress; a second start is a conflict.
        await ExpectAsync(
            await setup.Visualizer.Client.PostAsync($"/api/scenes/mine/{setup.SceneId}/start", null),
            HttpStatusCode.NoContent);
        await ExpectAsync(
            await setup.Visualizer.Client.PostAsync($"/api/scenes/mine/{setup.SceneId}/start", null),
            HttpStatusCode.Conflict);
        var managed = await ReadAsync(await setup.Manager.Client.GetAsync($"/api/orders/managed/{setup.OrderId}"));
        Assert.That(managed.GetProperty("status").GetString(), Is.EqualTo("InProgress"));

        // Time: add, edit own entry, manager reads plan and fact.
        var today = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd");
        var entryId = await CreatedIdAsync(setup.Visualizer.Client.PostAsJsonAsync(
            $"/api/scenes/mine/{setup.SceneId}/time-entries",
            new { workDate = today, hours = 3.5m, description = "Modeling" }));
        await ExpectAsync(
            await setup.Visualizer.Client.PutAsJsonAsync(
                $"/api/scenes/mine/{setup.SceneId}/time-entries/{entryId}",
                new { workDate = today, hours = 4m, description = "Modeling and materials" }),
            HttpStatusCode.OK);
        await ExpectAsync(
            await setup.Manager.Client.GetAsync(ScenePath(setup, "time-summary")),
            HttpStatusCode.OK);

        // A new render goes to internal review and is hidden from the client.
        var renderId = await UploadRenderAsync(setup);
        Assert.That(await SceneStatusAsync(setup), Is.EqualTo("InternalReview"));
        var hidden = await ReadAsync(await setup.Client.Client.GetAsync(ScenePath(setup, "renders")));
        Assert.That(Items(hidden), Is.Empty);
        await ExpectAsync(
            await setup.Client.Client.GetAsync(RenderPath(setup, renderId, "/file")),
            HttpStatusCode.NotFound);

        // After publishing, the client sees and downloads the same bytes.
        await ExpectAsync(
            await setup.Manager.Client.PostAsync(RenderPath(setup, renderId, "/publish"), null),
            HttpStatusCode.NoContent);
        var visible = await ReadAsync(await setup.Client.Client.GetAsync(ScenePath(setup, "renders")));
        Assert.That(Items(visible).Count(), Is.EqualTo(1));
        var download = await setup.Client.Client.GetAsync(RenderPath(setup, renderId, "/file"));
        await ExpectAsync(download, HttpStatusCode.OK);
        Assert.That(await download.Content.ReadAsByteArrayAsync(), Is.EqualTo(PngBytes));

        // Client accepts, manager closes.
        await ExpectAsync(
            await setup.Client.Client.PostAsync(RenderPath(setup, renderId, "/accept"), null),
            HttpStatusCode.NoContent);
        await ExpectAsync(
            await setup.Manager.Client.PostAsync(ScenePath(setup, "close"), null),
            HttpStatusCode.NoContent);

        // The second scene is still open, so the order cannot be completed yet.
        var complete = $"/api/orders/{setup.OrderId}/complete";
        await ExpectAsync(await setup.Manager.Client.PostAsync(complete, null), HttpStatusCode.Conflict);

        // Cancelling the second scene lets the order complete.
        await ExpectAsync(
            await setup.Manager.Client.PostAsJsonAsync(
                $"/api/orders/{setup.OrderId}/scenes/{secondSceneId}/cancel", new { reason = "Client dropped the room" }),
            HttpStatusCode.NoContent);
        Assert.That(await SceneStatusAsync(setup, secondSceneId), Is.EqualTo("Cancelled"));
        await ExpectAsync(await setup.Manager.Client.PostAsync(complete, null), HttpStatusCode.NoContent);

        var order = await ReadAsync(await setup.Client.Client.GetAsync($"/api/orders/{setup.OrderId}"));
        Assert.That(order.GetProperty("status").GetString(), Is.EqualTo("Completed"));
    }

    [Test]
    public async Task Client_correction_blocks_new_renders_until_classified_and_is_resolved_by_the_next_render()
    {
        var setup = await PlannedSceneAsync();
        await StartWorkAsync(setup);

        var firstRender = await UploadRenderAsync(setup);
        await ExpectAsync(await setup.Manager.Client.PostAsync(RenderPath(setup, firstRender, "/publish"), null),
            HttpStatusCode.NoContent);

        var revisionId = await CreatedIdAsync(setup.Client.Client.PostAsJsonAsync(
            RenderPath(setup, firstRender, "/revisions"), new { comment = "Make the wood lighter" }));
        Assert.That(await SceneStatusAsync(setup), Is.EqualTo("InProgress"));

        // The manager has not classified the request yet.
        var blocked = await setup.Visualizer.Client.PostAsync(
            $"/api/orders/{setup.OrderId}/scenes/{setup.SceneId}/renders", RenderForm());
        await ExpectAsync(blocked, HttpStatusCode.Conflict);

        await ExpectAsync(
            await setup.Manager.Client.PostAsJsonAsync(ScenePath(setup, $"revisions/{revisionId}/classify"),
                new { classification = "Correction", reason = "Within the agreed scope" }),
            HttpStatusCode.NoContent);

        var fixedRender = await UploadRenderAsync(setup);

        var revisions = await ReadAsync(await setup.Manager.Client.GetAsync(ScenePath(setup, "revisions")));
        var revision = Items(revisions).Single(item => item.GetProperty("id").GetInt32() == revisionId);
        Assert.Multiple(() =>
        {
            Assert.That(revision.GetProperty("classification").GetString(), Is.EqualTo("Correction"));
            Assert.That(revision.GetProperty("resolvedByRenderVersionId").GetInt32(), Is.EqualTo(fixedRender));
        });
    }

    [Test]
    public async Task Scope_change_creates_new_requirements_and_reopens_assessment()
    {
        var setup = await PlannedSceneAsync();
        await StartWorkAsync(setup);

        var render = await UploadRenderAsync(setup);
        await ExpectAsync(await setup.Manager.Client.PostAsync(RenderPath(setup, render, "/publish"), null),
            HttpStatusCode.NoContent);
        var revisionId = await CreatedIdAsync(setup.Client.Client.PostAsJsonAsync(
            RenderPath(setup, render, "/revisions"), new { comment = "Add a balcony view" }));

        await ExpectAsync(
            await setup.Manager.Client.PostAsJsonAsync(ScenePath(setup, $"revisions/{revisionId}/classify"),
                new { classification = "ScopeChange", reason = "New area", requirements = "Kitchen plus balcony, 4 views" }),
            HttpStatusCode.NoContent);

        Assert.That(await SceneStatusAsync(setup), Is.EqualTo("AwaitingAssessment"));
        var requirements = await ReadAsync(
            await setup.Visualizer.Client.GetAsync($"/api/scenes/mine/{setup.SceneId}/requirements"));
        Assert.That(requirements.GetProperty("versionNumber").GetInt32(), Is.EqualTo(2));
    }

    [Test]
    public async Task Other_users_cannot_see_or_change_someone_elses_order()
    {
        var setup = await PlannedSceneAsync();
        var otherClient = await CreateUserAsync();
        var otherManager = await CreateUserAsync(Roles.Manager);
        var otherVisualizer = await CreateUserAsync(Roles.Visualizer);

        await ExpectAsync(await otherClient.Client.GetAsync($"/api/orders/{setup.OrderId}"), HttpStatusCode.NotFound);
        await ExpectAsync(await otherClient.Client.GetAsync($"/api/orders/{setup.OrderId}/attachments"), HttpStatusCode.NotFound);
        await ExpectAsync(await otherManager.Client.GetAsync($"/api/orders/managed/{setup.OrderId}"), HttpStatusCode.NotFound);
        await ExpectAsync(
            await otherManager.Client.PostAsJsonAsync($"/api/orders/{setup.OrderId}/scenes", new { name = "Hall" }),
            HttpStatusCode.NotFound);
        await ExpectAsync(
            await otherVisualizer.Client.GetAsync($"/api/scenes/mine/{setup.SceneId}/requirements"),
            HttpStatusCode.NotFound);

        // A wrong order ID in a nested route does not reach the scene.
        await ExpectAsync(
            await setup.Manager.Client.GetAsync($"/api/orders/{setup.OrderId + 100000}/scenes/{setup.SceneId}/assessment"),
            HttpStatusCode.NotFound);

        // An order can be claimed only once.
        await ExpectAsync(await otherManager.Client.PostAsync($"/api/orders/{setup.OrderId}/claim", null),
            HttpStatusCode.Conflict);
    }

    [Test]
    public async Task Client_reads_the_scene_list_of_own_order_but_cannot_change_scenes()
    {
        var setup = await PlannedSceneAsync();
        var otherClient = await CreateUserAsync();

        var scenes = await setup.Client.Client.GetAsync($"/api/orders/{setup.OrderId}/scenes");
        await ExpectAsync(scenes, HttpStatusCode.OK);
        Assert.That(Items(await ReadAsync(scenes)).Single().GetProperty("id").GetInt32(), Is.EqualTo(setup.SceneId));

        await ExpectAsync(await otherClient.Client.GetAsync($"/api/orders/{setup.OrderId}/scenes"), HttpStatusCode.NotFound);
        await ExpectAsync(
            await setup.Client.Client.PostAsJsonAsync($"/api/orders/{setup.OrderId}/scenes", new { name = "Hall" }),
            HttpStatusCode.Forbidden);
        await ExpectAsync(
            await setup.Client.Client.GetAsync(ScenePath(setup, "assessment")),
            HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task Client_uploads_materials_that_the_assigned_visualizer_can_read()
    {
        var setup = await PlannedSceneAsync();

        var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent("Floor plan"u8.ToArray()), "file", "plan.txt");
        var attachmentId = await CreatedIdAsync(setup.Client.Client.PostAsync($"/api/orders/{setup.OrderId}/attachments", form));

        var download = await setup.Visualizer.Client.GetAsync(
            $"/api/orders/{setup.OrderId}/attachments/{attachmentId}/file");
        await ExpectAsync(download, HttpStatusCode.OK);
        Assert.That(await download.Content.ReadAsStringAsync(), Is.EqualTo("Floor plan"));
    }

    [Test]
    public async Task Chat_message_creates_a_notification_for_the_other_side()
    {
        var setup = await PlannedSceneAsync();

        await CreatedIdAsync(setup.Client.Client.PostAsJsonAsync(
            $"/api/orders/{setup.OrderId}/messages", new { content = "When will the first render be ready?" }));

        var notifications = await ReadAsync(await setup.Manager.Client.GetAsync("/api/notifications"));
        Assert.That(Items(notifications).Any(item => item.GetProperty("orderId").GetInt32() == setup.OrderId), Is.True);

        // The visualizer does not take part in the client chat.
        await ExpectAsync(
            await setup.Visualizer.Client.GetAsync($"/api/orders/{setup.OrderId}/messages"),
            HttpStatusCode.NotFound);
    }

    private static MultipartFormDataContent RenderForm()
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(PngBytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", "kitchen.png");
        return form;
    }
}

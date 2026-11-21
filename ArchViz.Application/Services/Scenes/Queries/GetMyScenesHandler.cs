namespace ArchViz.Application.Scenes;

public sealed class GetMyScenesHandler(
    ISceneQueries scenes)
{
    public async Task<IReadOnlyList<SceneResponse>> HandleAsync(
        string visualizerId,
        CancellationToken cancellationToken)
    {
        var assignedScenes = await scenes.GetAssignedToAsync(
            visualizerId,
            cancellationToken);

        return assignedScenes
            .Select(scene => new SceneResponse(
                scene.Id,
                scene.OrderId,
                scene.Name,
                scene.Status.ToString()))
            .ToList();
    }
}
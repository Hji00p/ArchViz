using ArchViz.Application.Common;

namespace ArchViz.Tests.Domain;

public sealed class FilePolicyTests
{
    [TestCase("kitchen.png")]
    [TestCase("kitchen.JPG")]
    [TestCase("kitchen.exr")]
    public void Render_images_are_accepted(string fileName)
    {
        Assert.That(FilePolicy.Validate(FileKind.Render, fileName, 1024), Is.Null);
    }

    [TestCase("model.blend")]
    [TestCase("plan.pdf")]
    public void Renders_must_be_images(string fileName)
    {
        Assert.That(FilePolicy.Validate(FileKind.Render, fileName, 1024), Does.Contain("not allowed"));
    }

    [TestCase("model.blend")]
    [TestCase("plan.pdf")]
    [TestCase("reference.png")]
    public void Attachments_accept_documents_3d_files_and_images(string fileName)
    {
        Assert.That(FilePolicy.Validate(FileKind.Attachment, fileName, 1024), Is.Null);
    }

    [Test]
    public void Executables_are_rejected()
    {
        Assert.That(FilePolicy.Validate(FileKind.Attachment, "setup.exe", 1024), Is.Not.Null);
    }

    [Test]
    public void Empty_and_oversized_files_are_rejected()
    {
        Assert.Multiple(() =>
        {
            Assert.That(FilePolicy.Validate(FileKind.Render, "a.png", 0), Is.Not.Null);
            Assert.That(FilePolicy.Validate(FileKind.Render, "a.png", FilePolicy.MaxRenderBytes + 1), Is.Not.Null);
            Assert.That(FilePolicy.Validate(FileKind.Attachment, "a.zip", FilePolicy.MaxAttachmentBytes), Is.Null);
        });
    }

    [Test]
    public void File_names_with_control_characters_are_rejected()
    {
        Assert.That(FilePolicy.Validate(FileKind.Render, "bad\nname.png", 1024), Is.Not.Null);
    }

    [Test]
    public void Image_signature_detects_png_and_rejects_text()
    {
        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        Assert.Multiple(() =>
        {
            Assert.That(FilePolicy.HasImageSignature(png), Is.True);
            Assert.That(FilePolicy.HasImageSignature("hello world"u8), Is.False);
        });
    }
}

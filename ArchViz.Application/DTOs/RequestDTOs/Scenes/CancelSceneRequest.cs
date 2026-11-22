using System.ComponentModel.DataAnnotations;

namespace ArchViz.Application.Scenes;

public sealed record CancelSceneRequest([Required, StringLength(2000)] string Reason);

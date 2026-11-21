using System.ComponentModel.DataAnnotations;

namespace ArchViz.Application.Communication;

public sealed record SendChatMessage([Required, StringLength(4000)] string Content);

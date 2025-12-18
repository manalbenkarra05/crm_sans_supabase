using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VigorCrm.Domain.Entities;

[Table("chatbot_knowledge_base")]
public class ChatbotKnowledgeBase
{
    [Key]
    [Column("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Column("question")]
    public string Question { get; set; } = string.Empty;

    [Column("answer")]
    public string Answer { get; set; } = string.Empty;

    [Column("keywords")]
    public string[]? Keywords { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("action_code")]
    public string? ActionCode { get; set; }
}

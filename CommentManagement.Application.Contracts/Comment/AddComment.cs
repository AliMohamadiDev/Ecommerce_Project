using System.ComponentModel.DataAnnotations;

namespace CommentManagement.Application.Contracts.Comment;

public class AddComment
{
    [Required, StringLength(50, MinimumLength = 2)]
    public string Name { get; set; }

    [Required, EmailAddress, StringLength(100)]
    public string Email { get; set; }
    public string? Website { get; set; }
    [Required, StringLength(1000, MinimumLength = 2)]
    public string Message { get; set; }
    public long OwnerRecordId { get; set; }
    public int Type { get; set; }
    public long ParentId { get; set; }
}
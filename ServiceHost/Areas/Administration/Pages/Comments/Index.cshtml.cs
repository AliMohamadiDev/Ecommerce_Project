using CommentManagement.Application.Contracts.Comment;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ServiceHost.Areas.Administration.Pages.Comments;

public class IndexModel : PageModel
{
    [TempData] public string Message { get; set; }

    public List<CommentViewModel> Comments;
    public CommentSearchModel SearchModel;
    private readonly ICommentApplication _commentApplication;

    public IndexModel(ICommentApplication commentApplication)
    {
        _commentApplication = commentApplication;
    }

    public void OnGet(CommentSearchModel searchModel)
    {
        Comments = _commentApplication.Search(searchModel);
    }
    
    public IActionResult OnPostCancel(long id)
    {
        var result = _commentApplication.Cancel(id);
        if (result.IsSucceeded)
        {
            return RedirectToPage("./Index");
        }

        Message = result.Message;
        return RedirectToPage("./Index");
    }

    public IActionResult OnPostConfirm(long id)
    {
        var result = _commentApplication.Confirm(id);
        if (result.IsSucceeded)
        {
            return RedirectToPage("./Index");
        }

        Message = result.Message;
        return RedirectToPage("./Index");
    }
}
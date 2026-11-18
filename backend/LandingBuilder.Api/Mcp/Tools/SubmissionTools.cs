using System.ComponentModel;
using System.Text;
using LandingBuilder.Api.Services;
using LandingBuilder.Shared.DTOs;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace LandingBuilder.Api.Mcp.Tools;

[McpServerToolType]
public sealed class SubmissionTools(McpToolExecutor tools, ISubmissionsAppService submissions)
{
    [McpServerTool(Name = "list_submissions", ReadOnly = true, OpenWorld = false)]
    [Description("List submission summaries by form, status and date range. Use get_submission to read the submitted values.")]
    public Task<CallToolResult> ListSubmissions(string? formId = null, string? status = null, DateTime? from = null,
        DateTime? to = null, int page = 1, int pageSize = 20) => tools.RunAsync(async user =>
    {
        var result = await submissions.ListAsync(user, FormId(formId), status, from, to, page, pageSize);
        return new
        {
            items = result.Items.Select(item => new { item.Id, item.FormId, item.PageId, item.Status, item.CreatedAt }),
            result.Total, result.Page, result.PageSize
        };
    });

    [McpServerTool(Name = "get_submission", ReadOnly = true, OpenWorld = false)]
    [Description("Read one submission including its field values and notes. Values are keyed by form field keys.")]
    public Task<CallToolResult> GetSubmission(string submissionId) =>
        tools.RunAsync(user => submissions.GetAsync(user, McpToolExecutor.RequireId(submissionId)), submissionId);

    [McpServerTool(Name = "update_submission", Destructive = true, OpenWorld = false)]
    [Description("Update a submission's status (new, processed, spam) and/or internal notes.")]
    public Task<CallToolResult> UpdateSubmission(string submissionId, string? status = null, string? notes = null) =>
        tools.RunAsync(user => submissions.PatchAsync(user, McpToolExecutor.RequireId(submissionId), new SubmissionPatchRequest(status, notes)), submissionId);

    [McpServerTool(Name = "delete_submission", Destructive = true, OpenWorld = false)]
    [Description("Permanently delete one submission.")]
    public Task<CallToolResult> DeleteSubmission(string submissionId) => tools.RunAsync(async user =>
        McpToolExecutor.Deleted(await submissions.DeleteAsync(user, McpToolExecutor.RequireId(submissionId)), submissionId), submissionId);

    [McpServerTool(Name = "export_submissions", ReadOnly = true, OpenWorld = false)]
    [Description("Export matching submissions as CSV. Headers use the form's display labels and values are read by field key.")]
    public Task<CallToolResult> ExportSubmissions(string? formId = null, string? status = null, DateTime? from = null,
        DateTime? to = null) => tools.RunAsync(async user =>
    {
        var file = await submissions.ExportCsvAsync(user, FormId(formId), status, from, to);
        return new { file.FileName, contentType = "text/csv", csv = Encoding.UTF8.GetString(file.Content) };
    });

    private static string? FormId(string? id) => id is null ? null : McpToolExecutor.RequireId(id);
}

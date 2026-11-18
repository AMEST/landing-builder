using System.ComponentModel;
using LandingBuilder.Api.Services;
using LandingBuilder.Shared.DTOs;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace LandingBuilder.Api.Mcp.Tools;

[McpServerToolType]
public sealed class FormTools(McpToolExecutor tools, IFormsAppService forms)
{
    [McpServerTool(Name = "list_forms", ReadOnly = true, OpenWorld = false)]
    [Description("List form summaries. Filter by a fragment of the form name.")]
    public Task<CallToolResult> ListForms(string? search = null, int page = 1, int pageSize = 20) =>
        tools.RunAsync(async user => ToolPage.From((await forms.ListAsync(user))
            .Where(form => search is null || form.Name.Contains(search, StringComparison.OrdinalIgnoreCase)), page, pageSize));

    [McpServerTool(Name = "get_form", ReadOnly = true, OpenWorld = false)]
    [Description("Read form fields, notifications and anti-spam settings.")]
    public Task<CallToolResult> GetForm(string formId) =>
        tools.RunAsync(user => forms.GetAsync(user, McpToolExecutor.RequireId(formId)), formId);

    [McpServerTool(Name = "create_form", Destructive = false, OpenWorld = false)]
    [Description("Create a form. Use the returned ID in feedback.props.formId.")]
    public Task<CallToolResult> CreateForm(FormWriteDto form) =>
        tools.RunAsync(user => forms.CreateAsync(user, ToForm(form)));

    [McpServerTool(Name = "update_form", Destructive = true, OpenWorld = true)]
    [Description("Replace a form's configuration. Preserve field keys to keep existing submissions connected to the correct fields.")]
    public Task<CallToolResult> UpdateForm(string formId, FormWriteDto form) =>
        tools.RunAsync(user => forms.UpdateAsync(user, McpToolExecutor.RequireId(formId), ToForm(form)), formId);

    [McpServerTool(Name = "delete_form", Destructive = true, OpenWorld = true)]
    [Description("Permanently delete a form. Feedback blocks referencing it may stop working.")]
    public Task<CallToolResult> DeleteForm(string formId) => tools.RunAsync(async user =>
        McpToolExecutor.Deleted(await forms.DeleteAsync(user, McpToolExecutor.RequireId(formId)), formId), formId);

    private static FormFullDto ToForm(FormWriteDto form) =>
        new(string.Empty, form.Name, default, form.Fields, form.SubmitLabel, form.SuccessMessage, form.Notifications, form.AntiSpam);
}

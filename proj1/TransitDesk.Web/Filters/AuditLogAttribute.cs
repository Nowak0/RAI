using System.Diagnostics;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.Filters;

namespace TransitDesk.Web.Filters;

public class AuditLogAttribute : ActionFilterAttribute
{
    private const string StopwatchItemKey = "AuditLog.Stopwatch";
    private const string DurationHeaderName= "X-Execution-Duration";

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        context.HttpContext.Items[StopwatchItemKey] = Stopwatch.StartNew();
        
        var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<AuditLogAttribute>>();
        logger.LogInformation(
            "Audit ip: {ClientIp} | Kkontroler: {Controller} | Akcja: {Action} | UTc: {TimestampUtc}",
            context.HttpContext.Connection.RemoteIpAddress?.ToString(),
            context.ActionDescriptor.RouteValues["controller"],
            context.ActionDescriptor.RouteValues["action"],
            DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
    }

    public override void OnActionExecuted(ActionExecutedContext context)
    {
        if (context.HttpContext.Items[StopwatchItemKey] is not Stopwatch stopwatch)
        {
            return;
        }
        
        stopwatch.Stop();
        context.HttpContext.Response.Headers[DurationHeaderName] = stopwatch.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture);
    }
}
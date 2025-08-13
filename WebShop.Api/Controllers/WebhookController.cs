using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebShop.Api.Data;
using WebShop.Api.Models;

namespace Shop.Api.Controllers;

[ApiController]
[Route("webhook/stripe")]
public class WebhookController(AppDbContext db, IConfiguration cfg, ILogger<WebhookController> log) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Handle()
    {
        var json = await new StreamReader(Request.Body).ReadToEndAsync();
        var sig = Request.Headers["Stripe-Signature"];
        var secret = cfg["Stripe:WebhookSecret"];

        try
        {
            var ev = Stripe.EventUtility.ConstructEvent(json, sig, secret);
            if (ev.Type == "checkout.session.completed")
            {
                var session = (Stripe.Checkout.Session)ev.Data.Object;
                var order = await db.Orders.FirstOrDefaultAsync(o => o.StripeSessionId == session.Id);
                if (order is not null)
                {
                    order.Status = (WebShop.Api.Models.OrderStatus)OrderStatus.Paid;
                    await db.SaveChangesAsync();
                }
            }
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Invalid webhook");
            return BadRequest();
        }
        return Ok();
    }
}

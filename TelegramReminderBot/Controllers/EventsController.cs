using Microsoft.AspNetCore.Mvc;
using TelegramReminderBot.Services;

namespace TelegramReminderBot.Controllers;

public class EventsController : Controller
{
    private readonly IEventService _eventService;

    public EventsController(IEventService eventService)
    {
        _eventService = eventService;
    }

    [HttpGet("/events")]
    public async Task<IActionResult> Index()
    {
        var events = await _eventService.GetAllEventsAsync();
        return View(events);
    }

    [HttpGet("/events/edit/{id}")]
    public async Task<IActionResult> Edit(long id)
    {
        var evt = await _eventService.GetEventByIdAsync(id);
        if (evt == null)
        {
            return NotFound();
        }
        return View(evt);
    }

    [HttpPost("/events/update")]
    public async Task<IActionResult> Update(long id, string title, DateTime startTime, int notifyBefore)
    {
        await _eventService.UpdateEventAsync(id, title, startTime, notifyBefore);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/events/delete/{id}")]
    public async Task<IActionResult> Delete(long id)
    {
        await _eventService.DeleteEventAsync(id);
        return RedirectToAction(nameof(Index));
    }
}

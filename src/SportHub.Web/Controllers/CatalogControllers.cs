using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportHub.Application.Catalog;
using SportHub.Domain.Entities;

namespace SportHub.Web.Controllers;

[ApiController, Route("api/centers")]
public class CentersController(CatalogService catalog, CatalogAdminService admin) : ControllerBase
{
    [HttpGet]
    public Task<List<CenterDto>> Get(CancellationToken ct) => catalog.GetCentersAsync(ct);

    [Authorize(Roles = "Admin"), HttpPost]
    public async Task<IActionResult> Create(CenterInput input, CancellationToken ct) =>
        CreatedAtAction(nameof(Get), new { id = await admin.SaveCenterAsync(null, input, ct) });

    [Authorize(Roles = "Admin"), HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, CenterInput input, CancellationToken ct)
    {
        await admin.SaveCenterAsync(id, input, ct);
        return NoContent();
    }

    [Authorize(Roles = "Admin"), HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await admin.DeleteCenterAsync(id, ct);
        return NoContent();
    }
}

[ApiController, Route("api/halls")]
public class HallsController(CatalogService catalog, CatalogAdminService admin) : ControllerBase
{
    [HttpGet]
    public Task<List<HallDto>> Get(SportType? sport, int? centerId, CancellationToken ct) =>
        catalog.GetHallsAsync(sport, centerId, ct);

    [HttpGet("{id:int}/hours")]
    public Task<List<HourDto>> GetHours(int id, DateTime date, CancellationToken ct) => catalog.GetHallHoursAsync(id, date, ct);

    [Authorize(Roles = "Admin"), HttpPost]
    public async Task<IActionResult> Create(HallInput input, CancellationToken ct) =>
        CreatedAtAction(nameof(Get), new { id = await admin.SaveHallAsync(null, input, ct) });

    [Authorize(Roles = "Admin"), HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, HallInput input, CancellationToken ct)
    {
        await admin.SaveHallAsync(id, input, ct);
        return NoContent();
    }

    [Authorize(Roles = "Admin"), HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await admin.DeleteHallAsync(id, ct);
        return NoContent();
    }
}

[ApiController, Route("api/trainers")]
public class TrainersController(CatalogService catalog, CatalogAdminService admin) : ControllerBase
{
    [HttpGet]
    public Task<List<TrainerDto>> Get(SportType? sport, CancellationToken ct) => catalog.GetTrainersAsync(sport, ct);

    [Authorize(Roles = "Admin"), HttpPost]
    public async Task<IActionResult> Create(TrainerInput input, CancellationToken ct) =>
        CreatedAtAction(nameof(Get), new { id = await admin.SaveTrainerAsync(null, input, ct) });

    [Authorize(Roles = "Admin"), HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, TrainerInput input, CancellationToken ct)
    {
        await admin.SaveTrainerAsync(id, input, ct);
        return NoContent();
    }

    [Authorize(Roles = "Admin"), HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await admin.DeleteTrainerAsync(id, ct);
        return NoContent();
    }
}

[ApiController, Route("api/sections")]
public class SectionsController(CatalogService catalog, CatalogAdminService admin) : ControllerBase
{
    [HttpGet]
    public Task<List<SectionDto>> Get(SportType? sport, SkillLevel? level, AgeCategory? age, CancellationToken ct) =>
        catalog.GetSectionsAsync(sport, level, age, ct);

    [HttpGet("{id:int}/sessions")]
    public Task<List<SessionDto>> GetSessions(int id, CancellationToken ct) => catalog.GetSessionsAsync(id, ct);

    [Authorize(Roles = "Admin"), HttpPost]
    public async Task<IActionResult> Create(SectionInput input, CancellationToken ct) =>
        CreatedAtAction(nameof(Get), new { id = await admin.SaveSectionAsync(null, input, ct) });

    [Authorize(Roles = "Admin"), HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, SectionInput input, CancellationToken ct)
    {
        await admin.SaveSectionAsync(id, input, ct);
        return NoContent();
    }

    [Authorize(Roles = "Admin"), HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await admin.DeleteSectionAsync(id, ct);
        return NoContent();
    }
}

[ApiController, Route("api/promotions")]
public class PromotionsController(CatalogService catalog, CatalogAdminService admin) : ControllerBase
{
    [HttpGet]
    public Task<List<PromotionDto>> Get(CancellationToken ct, bool onlyActive = true) => catalog.GetPromotionsAsync(onlyActive, ct);

    [Authorize(Roles = "Admin"), HttpPost]
    public async Task<IActionResult> Create(PromotionInput input, CancellationToken ct) =>
        CreatedAtAction(nameof(Get), new { id = await admin.SavePromotionAsync(null, input, ct) });

    [Authorize(Roles = "Admin"), HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, PromotionInput input, CancellationToken ct)
    {
        await admin.SavePromotionAsync(id, input, ct);
        return NoContent();
    }

    [Authorize(Roles = "Admin"), HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await admin.DeletePromotionAsync(id, ct);
        return NoContent();
    }
}

using Microsoft.AspNetCore.Mvc;
using UniversityTasksDbFirstApi.DTOs;
using UniversityTasksDbFirstApi.Services;

namespace UniversityTasksDbFirstApi.Controllers;

[ApiController]
[Route("api/submissions")]
public class SubmissionsController : ControllerBase
{
    private readonly SubmissionService _submissionService;

    public SubmissionsController(SubmissionService submissionService)
    {
        _submissionService = submissionService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateSubmission(CreateSubmissionDto dto)
    {
        var result = await _submissionService.CreateSubmissionAsync(dto);

        return ToActionResult(result);
    }

    [HttpPut("{idSubmission:int}/grade")]
    public async Task<IActionResult> GradeSubmission(
        int idSubmission,
        GradeSubmissionDto dto)
    {
        var result = await _submissionService.GradeSubmissionAsync(idSubmission, dto);

        return ToActionResult(result);
    }

    [HttpDelete("{idSubmission:int}")]
    public async Task<IActionResult> DeleteSubmission(int idSubmission)
    {
        var result = await _submissionService.DeleteSubmissionAsync(idSubmission);

        return ToActionResult(result);
    }

    private IActionResult ToActionResult<T>(ServiceResult<T> result)
    {
        return result.StatusCode switch
        {
            StatusCodes.Status200OK => Ok(result.Data),
            StatusCodes.Status201Created => StatusCode(StatusCodes.Status201Created, result.Data),
            StatusCodes.Status204NoContent => NoContent(),
            StatusCodes.Status400BadRequest => BadRequest(result.ErrorMessage),
            StatusCodes.Status404NotFound => NotFound(result.ErrorMessage),
            StatusCodes.Status409Conflict => Conflict(result.ErrorMessage),
            _ => StatusCode(StatusCodes.Status500InternalServerError, "Unexpected error.")
        };
    }
}
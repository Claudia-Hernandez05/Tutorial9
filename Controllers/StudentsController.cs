using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversityTasksDbFirstApi.Data;
using UniversityTasksDbFirstApi.DTOs;

namespace UniversityTasksDbFirstApi.Controllers;

[ApiController]
[Route("api/students")]
public class StudentsController : ControllerBase
{
    private readonly UniversityTasksDbContext _context;

    public StudentsController(UniversityTasksDbContext context)
    {
        _context = context;
    }

    [HttpGet("{idStudent:int}/dashboard")]
    public async Task<ActionResult<StudentDashboardDto>> GetStudentDashboard(int idStudent)
    {
        var student = await _context.Students
            .AsNoTracking()
            .Where(s => s.StudentId == idStudent)
            .Select(s => new StudentDashboardDto
            {
                StudentId = s.StudentId,
                IndexNumber = s.IndexNumber,
                FullName = s.FirstName + " " + s.LastName,
                IsActive = s.IsActive,

                Enrollments = s.Enrollments
                    .Select(e => new StudentEnrollmentDto
                    {
                        EnrollmentId = e.EnrollmentId,
                        CourseId = e.CourseId,
                        CourseCode = e.Course.Code,
                        CourseName = e.Course.Name,
                        EnrolledAt = e.EnrolledAt,
                        Status = e.Status
                    })
                    .ToList(),

                Submissions = s.Submissions
                    .Select(sub => new StudentSubmissionDto
                    {
                        SubmissionId = sub.SubmissionId,
                        AssignmentId = sub.AssignmentId,
                        AssignmentTitle = sub.Assignment.Title,
                        CourseCode = sub.Assignment.Course.Code,
                        RepositoryUrl = sub.RepositoryUrl,
                        SubmittedAt = sub.SubmittedAt,
                        Score = sub.Score,
                        Feedback = sub.Feedback,
                        Status = sub.Status
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        if (student is null)
        {
            return NotFound($"Student with id {idStudent} was not found.");
        }

        return Ok(student);
    }
}
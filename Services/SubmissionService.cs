using Microsoft.EntityFrameworkCore;
using UniversityTasksDbFirstApi.Data;
using UniversityTasksDbFirstApi.DTOs;
using UniversityTasksDbFirstApi.Models;

namespace UniversityTasksDbFirstApi.Services;

public class SubmissionService
{
    private readonly UniversityTasksDbContext _context;

    public SubmissionService(UniversityTasksDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<SubmissionDto>> CreateSubmissionAsync(CreateSubmissionDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.RepositoryUrl))
        {
            return ServiceResult<SubmissionDto>.BadRequest("RepositoryUrl cannot be blank.");
        }

        if (!dto.RepositoryUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return ServiceResult<SubmissionDto>.BadRequest("RepositoryUrl must start with https://.");
        }

        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.StudentId == dto.StudentId);

        if (student is null)
        {
            return ServiceResult<SubmissionDto>.NotFound("Student not found.");
        }

        if (!student.IsActive)
        {
            return ServiceResult<SubmissionDto>.BadRequest("Student is not active.");
        }

        var assignment = await _context.Assignments
            .FirstOrDefaultAsync(a => a.AssignmentId == dto.AssignmentId);

        if (assignment is null)
        {
            return ServiceResult<SubmissionDto>.NotFound("Assignment not found.");
        }

        if (!assignment.IsPublished)
        {
            return ServiceResult<SubmissionDto>.BadRequest("Assignment is not published.");
        }

        var isEnrolled = await _context.Enrollments.AnyAsync(e =>
            e.StudentId == dto.StudentId &&
            e.CourseId == assignment.CourseId &&
            (e.Status == "Active" || e.Status == "Completed"));

        if (!isEnrolled)
        {
            return ServiceResult<SubmissionDto>.BadRequest(
                "Student is not actively or successfully enrolled in this assignment course.");
        }

        var alreadySubmitted = await _context.Submissions.AnyAsync(s =>
            s.StudentId == dto.StudentId &&
            s.AssignmentId == dto.AssignmentId);

        if (alreadySubmitted)
        {
            return ServiceResult<SubmissionDto>.Conflict(
                "This student has already submitted this assignment.");
        }

        var now = DateTime.Now;

        var submission = new Submission
        {
            AssignmentId = dto.AssignmentId,
            StudentId = dto.StudentId,
            RepositoryUrl = dto.RepositoryUrl.Trim(),
            SubmittedAt = now,
            Status = assignment.IsOverdue(now) ? "Late" : "Submitted"
        };

        _context.Submissions.Add(submission);
        await _context.SaveChangesAsync();

        var result = await _context.Submissions
            .AsNoTracking()
            .Include(s => s.Student)
            .Include(s => s.Assignment)
            .Where(s => s.SubmissionId == submission.SubmissionId)
            .Select(s => new SubmissionDto
            {
                SubmissionId = s.SubmissionId,
                StudentId = s.StudentId,
                Student = s.Student.FirstName + " " + s.Student.LastName,
                AssignmentId = s.AssignmentId,
                Assignment = s.Assignment.Title,
                RepositoryUrl = s.RepositoryUrl,
                SubmittedAt = s.SubmittedAt,
                Status = s.Status,
                Score = s.Score,
                Feedback = s.Feedback
            })
            .FirstAsync();

        return ServiceResult<SubmissionDto>.Created(result);
    }

    public async Task<ServiceResult<SubmissionDto>> GradeSubmissionAsync(int idSubmission, GradeSubmissionDto dto)
    {
        var submission = await _context.Submissions
            .Include(s => s.Student)
            .Include(s => s.Assignment)
            .FirstOrDefaultAsync(s => s.SubmissionId == idSubmission);

        if (submission is null)
        {
            return ServiceResult<SubmissionDto>.NotFound("Submission not found.");
        }

        if (dto.Score < 0)
        {
            return ServiceResult<SubmissionDto>.BadRequest("Score cannot be lower than 0.");
        }

        if (dto.Score > submission.Assignment.MaxPoints)
        {
            return ServiceResult<SubmissionDto>.BadRequest(
                $"Score cannot be higher than assignment max points ({submission.Assignment.MaxPoints}).");
        }

        submission.Score = dto.Score;
        submission.Feedback = dto.Feedback;
        submission.Status = "Graded";

        await _context.SaveChangesAsync();

        var result = new SubmissionDto
        {
            SubmissionId = submission.SubmissionId,
            StudentId = submission.StudentId,
            Student = submission.Student.FirstName + " " + submission.Student.LastName,
            AssignmentId = submission.AssignmentId,
            Assignment = submission.Assignment.Title,
            RepositoryUrl = submission.RepositoryUrl,
            SubmittedAt = submission.SubmittedAt,
            Status = submission.Status,
            Score = submission.Score,
            Feedback = submission.Feedback
        };

        return ServiceResult<SubmissionDto>.Ok(result);
    }

    public async Task<ServiceResult<bool>> DeleteSubmissionAsync(int idSubmission)
    {
        var submission = await _context.Submissions
            .FirstOrDefaultAsync(s => s.SubmissionId == idSubmission);

        if (submission is null)
        {
            return ServiceResult<bool>.NotFound("Submission not found.");
        }

        if (submission.Status == "Graded")
        {
            return ServiceResult<bool>.BadRequest("A graded submission cannot be deleted.");
        }

        _context.Submissions.Remove(submission);
        await _context.SaveChangesAsync();

        return ServiceResult<bool>.NoContent();
    }
}

public class ServiceResult<T>
{
    public int StatusCode { get; private set; }
    public string? ErrorMessage { get; private set; }
    public T? Data { get; private set; }

    private ServiceResult(int statusCode, T? data = default, string? errorMessage = null)
    {
        StatusCode = statusCode;
        Data = data;
        ErrorMessage = errorMessage;
    }

    public static ServiceResult<T> Ok(T data)
    {
        return new ServiceResult<T>(StatusCodes.Status200OK, data);
    }

    public static ServiceResult<T> Created(T data)
    {
        return new ServiceResult<T>(StatusCodes.Status201Created, data);
    }

    public static ServiceResult<T> NoContent()
    {
        return new ServiceResult<T>(StatusCodes.Status204NoContent);
    }

    public static ServiceResult<T> BadRequest(string message)
    {
        return new ServiceResult<T>(StatusCodes.Status400BadRequest, default, message);
    }

    public static ServiceResult<T> NotFound(string message)
    {
        return new ServiceResult<T>(StatusCodes.Status404NotFound, default, message);
    }

    public static ServiceResult<T> Conflict(string message)
    {
        return new ServiceResult<T>(StatusCodes.Status409Conflict, default, message);
    }
}
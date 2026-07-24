using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Repositories.Interfaces;

namespace TalentRecruitment.API.Repositories;

/// <summary>EF Core implementation of <see cref="IInterviewEvaluationRepository"/>.</summary>
public class InterviewEvaluationRepository : IInterviewEvaluationRepository
{
    private readonly ApplicationDbContext _db;

    public InterviewEvaluationRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<bool> ExistsAsync(Guid interviewId, Guid evaluatorUserId, CancellationToken cancellationToken) =>
        _db.InterviewEvaluations.AnyAsync(e => e.InterviewId == interviewId && e.EvaluatorUserId == evaluatorUserId, cancellationToken);

    public Task<Interview?> GetAssignedTrackedInterviewAsync(Guid interviewId, Guid interviewerUserId, CancellationToken cancellationToken) =>
        _db.Interviews
            .Include(i => i.Evaluation)
            .FirstOrDefaultAsync(i => i.Id == interviewId && i.InterviewerUserId == interviewerUserId, cancellationToken);

    public Task<InterviewEvaluation?> GetHiringManagerEvaluationAsync(Guid interviewId, Guid interviewerUserId, CancellationToken cancellationToken) =>
        _db.InterviewEvaluations
            .AsNoTracking()
            .Include(e => e.Evaluator)
            .FirstOrDefaultAsync(e => e.InterviewId == interviewId && e.EvaluatorUserId == interviewerUserId, cancellationToken);

    public Task<InterviewEvaluation?> GetRecruiterEvaluationAsync(Guid interviewId, Guid recruiterId, CancellationToken cancellationToken) =>
        _db.InterviewEvaluations
            .AsNoTracking()
            .Include(e => e.Evaluator)
            .Include(e => e.Interview).ThenInclude(i => i.JobApplication).ThenInclude(a => a.JobPosting)
            .FirstOrDefaultAsync(
                e => e.InterviewId == interviewId && e.Interview.JobApplication.JobPosting.CreatedByRecruiterId == recruiterId,
                cancellationToken);

    public void AddEvaluation(InterviewEvaluation evaluation) => _db.InterviewEvaluations.Add(evaluation);
}

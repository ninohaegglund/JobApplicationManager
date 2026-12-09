namespace JobApplicationManager.API.Features.Profile.DTOs;

public class JobAnalysisDto
{
    public string MatchSummary { get; set; } = string.Empty;
    public string[] MatchingSkills { get; set; } = [];
    public string[] MissingOrGapSkills { get; set; } = [];
    public string[] TalkingPoints { get; set; } = [];
    public string[] InterviewQuestions { get; set; } = [];
    public bool IsAiGenerated { get; set; }
}

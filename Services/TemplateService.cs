using Forms.Controllers;
using Forms.Data.Entities;
using Forms.Models.TemplateModels;
using Forms.Repositories;
using MudBlazor.Extensions;

namespace Forms.Services;

// TODO: add Async to all method names

public class TemplateService(IRepository<Template> templateRepository, AnswerService answerService)
{
    public async Task<IEnumerable<Template>> GetByUserAsync(string userId)
    {
        var spec = new Specification<Template>(
            t => t.AuthorId == userId,
            q => q.OrderByDescending(t => t.CreatedAt)
        );
        // TODO: refactor
        spec.AddInclude(t => t.Topic);
        spec.AddInclude(t => t.Tags);
        spec.AddInclude(t => t.Questions.OrderBy(q => q.Order));
        spec.AddInclude(t => t.Likes);
        var result = await templateRepository.GetBySpecificationAsync(spec);
        return result;
    }

    public async Task<Template?> GetByIdAsync(string templateId)
    {
        var spec = new SpecificationSingle<Template>(t => t.Id == templateId);
        spec.AddInclude(t => t.Topic);
        spec.AddInclude(t => t.Tags);
        spec.AddInclude(t => t.Questions.OrderBy(q => q.Order));
        spec.AddInclude(t => t.Likes);
        spec.AddInclude(t => t.TemplateAccesses);
        var result = await templateRepository.GetBySpecificationSingleAsync(spec);
        return result;
    }

    public async Task AddAsync(Template template)
    {
        await templateRepository.AddAsync(template);
    }

    public async Task DeleteByIdAsync(string templateId)
    {
        var spec = new SpecificationSingle<Template>(t => t.Id == templateId);
        await templateRepository.DeleteBySpecificationSingleAsync(spec);
    }

    public async Task DeleteByIdsAsync(IEnumerable<string> ids)
    {
        var spec = new Specification<Template>(t => ids.Contains(t.Id));
        await templateRepository.DeleteBySpecificationAsync(spec);
    }

    public async Task UpdateAsync(Template template)
    {
        await templateRepository.UpdateAsync(template);
    }

    public async Task ToggleLike(string userId, Template template)
    {
        var UserLike = template.Likes.Find(l => l.UserId == userId);
        if (UserLike == null)
        {
            template.Likes.Add(new() { UserId = userId });
        }
        else
        {
            template.Likes.Remove(UserLike);
        }
        await UpdateAsync(template);
    }

    public async Task PublishByIdAsync(string id)
    {
        var spec = new SpecificationSingle<Template>(t => t.Id == id);
        var template = await templateRepository.GetBySpecificationSingleAsync(spec);
        if (template == null)
        {
            return;
        }
        PublishTemplate(template);
        await templateRepository.UpdateAsync(template);
    }

    public async Task HideByIdAsync(string id)
    {
        var spec = new SpecificationSingle<Template>(t => t.Id == id);
        var template = await templateRepository.GetBySpecificationSingleAsync(spec);
        if (template == null)
        {
            return;
        }
        HideTemplate(template);
        await templateRepository.UpdateAsync(template);
    }

    private void PublishTemplate(Template template)
    {
        template.IsPublished = true;
    }

    private void HideTemplate(Template template)
    {
        template.IsPublished = false;
    }

    public async Task PublishByIdsAsync(IEnumerable<string> ids)
    {
        var spec = new Specification<Template>(t => ids.Contains(t.Id));
        var templates = await templateRepository.GetBySpecificationAsync(spec);
        foreach (var t in templates)
        {
            t.IsPublished = true;
        }
        await templateRepository.UpdateRangeAsync(templates);
    }

    public async Task HideByIdsAsync(IEnumerable<string> ids)
    {
        var spec = new Specification<Template>(t => ids.Contains(t.Id));
        var templates = await templateRepository.GetBySpecificationAsync(spec);
        foreach (var t in templates)
        {
            t.IsPublished = false;
        }
        await templateRepository.UpdateRangeAsync(templates);
    }

    public async Task AddFormAsync(Form form, string templateId)
    {
        var template = await GetByIdAsync(templateId);
        if (template == null)
        {
            throw new NullReferenceException("Template not found");
        }
        template.Forms.Add(form);
        await templateRepository.UpdateAsync(template);
    }

    public async Task<IEnumerable<PresentTemplateModel>> GetLatestTemplatesAsync(int number)
    {
        var spec = new Specification<Template>(
            t => t.IsPublished == true,
            q => q.OrderByDescending(t => t.CreatedAt)
        );
        spec.ApplyPaging(0, number);
        spec.AddInclude(t => t.Forms);
        spec.AddInclude(t => t.Tags);
        spec.AddInclude(t => t.Likes);
        spec.AddInclude(t => t.Author);
        var templates = await templateRepository.GetBySpecificationAsync(spec);
        return templates.Select(t => new PresentTemplateModel()
        {
            Id = t.Id,
            Title = t.Title,
            ImageUrl = t.ImageUrl,
            AuthorName = t.Author.UserName!,
            Description = t.Description,
            FilledFormsCount = t.Forms.Count,
        });
    }

    public async Task<IEnumerable<PresentTemplateModel>> GetPopularTemplatesAsync(int number)
    {
        var spec = new Specification<Template>(
            t => t.IsPublished == true,
            q => q.OrderByDescending(t => t.Forms.Count())
        );
        spec.ApplyPaging(0, number);
        spec.AddInclude(t => t.Forms);
        spec.AddInclude(t => t.Tags);
        spec.AddInclude(t => t.Likes);
        spec.AddInclude(t => t.Author);
        var templates = await templateRepository.GetBySpecificationAsync(spec);
        return templates.Select(t => new PresentTemplateModel()
        {
            Id = t.Id,
            Title = t.Title,
            ImageUrl = t.ImageUrl,
            AuthorName = t.Author.UserName!,
            Description = t.Description,
            FilledFormsCount = t.Forms.Count,
        });
    }

    public async Task<object> GetAggregatedResults(string apiToken)
    {
        var spec =
            new Specification<Template>(
            // t => t.Author.ApiToken == apiToken && t.IsPublished == true,
            // q => q.OrderByDescending(t => t.CreatedAt)
            );
        spec.AddInclude(t => t.Author);
        spec.AddInclude(t => t.Questions);

        var templates = await templateRepository.GetBySpecificationAsync(spec);
        var result = new List<TemplateDto>();

        foreach (var template in templates)
        {
            var questions = new List<QuestionDto>();
            foreach (var question in template.Questions)
            {
                var aggregatedResults = await CalculateAggregatedResults(question);
                questions.Add(
                    new QuestionDto
                    {
                        Id = question.Id,
                        Text = question.QuestionText,
                        Type = QuestionTypeToString(question.Type),
                        AggregatedResults = aggregatedResults,
                    }
                );
            }

            result.Add(
                new TemplateDto
                {
                    Id = template.Id,
                    Title = template.Title,
                    Author = template.Author.UserName!,
                    Questions = questions,
                }
            );
        }

        return result;
    }

    private static string QuestionTypeToString(QuestionType type) =>
        type switch
        {
            QuestionType.SingleLine => "SingleLine",
            QuestionType.Number => "Number",
            QuestionType.Boolean => "Boolean",
            QuestionType.MultiLine => "MultiLine",
            _ => throw new ArgumentException($"Invalid question type: {type}"),
        };

    private async Task<AggregatedResultsDto> CalculateAggregatedResults(Question question)
    {
        var answers = await answerService.GetByQuestionAsync(question.Id);

        if (question.Type == QuestionType.Number)
        {
            var numericAnswers = answers.Select(a => (a as NumberAnswer)!.AnswerNumber).ToList();

            return new AggregatedResultsDto
            {
                Average = numericAnswers.Average(),
                Min = numericAnswers.Min(),
                Max = numericAnswers.Max(),
                MostPopularAnswers = null, // Не актуально для числовых вопросов
            };
        }
        else if (question.Type == QuestionType.SingleLine)
        {
            var mostPopularAnswers = answers
                .GroupBy(a => (a as SingleLineAnswer)!.AnswerText)
                .OrderByDescending(g => g.Count())
                .Take(3)
                .Select(g => g.Key)
                .ToList();

            return new AggregatedResultsDto
            {
                Average = null, // Не актуально для текстовых вопросов
                Min = null,
                Max = null,
                MostPopularAnswers = mostPopularAnswers,
            };
        }

        return new AggregatedResultsDto();
    }
}

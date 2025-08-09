using Forms.Services;
using Microsoft.AspNetCore.Mvc;

namespace Forms.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AggregationApiController(TemplateService templateService) : ControllerBase
{
    [HttpGet("aggregation")]
    public IActionResult GetAggregatedResults([FromQuery] string apiToken)
    {
        var results = templateService.GetAggregatedResults(apiToken);
        if (results == null)
        {
            return Unauthorized("Invalid API Token.");
        }
        return Ok(results);
    }
}

public class TemplateDto
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public List<QuestionDto> Questions { get; set; } = [];
}

public class QuestionDto
{
    public string Id { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public AggregatedResultsDto AggregatedResults { get; set; } = null!;
}

public class AggregatedResultsDto
{
    public double? Average { get; set; }
    public double? Min { get; set; }
    public double? Max { get; set; }
    public List<string>? MostPopularAnswers { get; set; }
}

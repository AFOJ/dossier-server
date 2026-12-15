using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Dossier.Validation;
using Xunit;

public sealed class ValidationTests(ServerFactory factory) : IClassFixture<ServerFactory>
{
    [Theory]
    [InlineData("January 2025", true)]
    [InlineData("Jan 2025", true)]
    [InlineData("2025", true)]
    [InlineData("Summer 2025", false)]
    [InlineData("03-25/2025", false)]
    public void Resume_dates_use_supported_formats(string date, bool valid)
    {
        var payload = JsonNode.Parse(
            """{"title":"Test","contact":{"full_name":"Jane"},"sections":[{"type":"projects","title":"Projects","projects":[{"name":"Test","technologies":[],"bullets":[]}]}]}"""
        )!;
        payload["sections"]![0]!["projects"]![0]!["start_date"] = date;
        var errors = new PayloadValidator().Validate(payload, true);
        Assert.Equal(valid, errors.Count == 0);
    }

    [Theory]
    [InlineData("17 September 2025", true)]
    [InlineData("17 Sep 2025", true)]
    [InlineData("11 September 2026", true)]
    [InlineData("29 Feb 2024", true)]
    [InlineData("29 Feb 2025", false)]
    [InlineData("31 April 2025", false)]
    [InlineData("99 September 2025", false)]
    [InlineData("September 11, 2026", false)]
    [InlineData("2025-09-17", false)]
    public void Cover_letter_dates_use_letter_formats(string date, bool valid)
    {
        var payload = JsonNode.Parse(
            """{"title":"Test","body":"Hello","contact":{"full_name":"Jane"}}"""
        )!;
        payload["date"] = date;
        var errors = new PayloadValidator().Validate(payload, false);
        Assert.Equal(valid, errors.Count == 0);
    }

    [Theory]
    [InlineData("", "2025", true)]
    [InlineData("2021", "", false)]
    [InlineData("2021", "2025", true)]
    [InlineData("2021", "In progress", true)]
    public void Education_start_requires_an_end_or_progress(string start, string end, bool valid)
    {
        var payload = JsonNode.Parse(
            """{"title":"Test","contact":{"full_name":"Jane"},"sections":[{"type":"education","title":"Education","institutions":[{"name":"School","degree":"Degree"}]}]}"""
        )!;
        var institution = payload["sections"]![0]!["institutions"]![0]!;
        if (start.Length > 0)
            institution["start_date"] = start;
        if (end.Length > 0)
            institution["end_date"] = end;
        Assert.Equal(valid, new PayloadValidator().Validate(payload, true).Count == 0);
    }

    [Theory]
    [InlineData("{\"title\":\"\",\"contact\":{},\"sections\":[]}")]
    [InlineData(
        "{\"title\":\"Test\",\"contact\":{\"full_name\":\"Jane\",\"unknown\":1},\"sections\":[]}"
    )]
    public async Task Invalid_resume_returns_validation_details(string payload)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsync(
            "/api/resumes/process",
            new StringContent(payload, Encoding.UTF8, "application/json")
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("VALIDATION_ERROR", body.GetProperty("error").GetProperty("code").GetString());
        Assert.True(body.GetProperty("error").GetProperty("details").GetArrayLength() > 0);
    }

    [Fact]
    public async Task Malformed_json_is_client_error()
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsync(
            "/api/resumes/process",
            new StringContent("{bad", Encoding.UTF8, "application/json")
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(
            "MALFORMED_REQUEST",
            body.GetProperty("error").GetProperty("code").GetString()
        );
    }
}

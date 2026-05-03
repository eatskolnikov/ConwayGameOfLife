using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConwayGameOfLife.Models;

namespace ConwayGameOfLife.Tests;

public class BoardsApiTests : IClassFixture<ConwayApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _client;

    public BoardsApiTests(ConwayApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Post_creates_board_and_returns_id()
    {
        var payload = new BoardStateDocument
        {
            Width = 3,
            Height = 3,
            LiveCells = [new CellCoordinate(1, 1)]
        };

        var response = await _client.PostAsJsonAsync("/api/boards", payload, JsonOptions);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<BoardCreatedResponseDto>(JsonOptions);
        Assert.NotNull(created);
        Assert.NotEqual(Guid.Empty, created.Id);
    }

    [Fact]
    public async Task Post_next_returns_empty_for_lonely_cell()
    {
        var payload = new BoardStateDocument
        {
            Width = 3,
            Height = 3,
            LiveCells = [new CellCoordinate(1, 1)]
        };
        var post = await _client.PostAsJsonAsync("/api/boards", payload, JsonOptions);
        var id = (await post.Content.ReadFromJsonAsync<BoardCreatedResponseDto>(JsonOptions))!.Id;

        var next = await _client.PostAsync($"/api/boards/{id}/next", null);
        Assert.Equal(HttpStatusCode.OK, next.StatusCode);
        var board = await next.Content.ReadFromJsonAsync<BoardStateDocument>(JsonOptions);
        Assert.NotNull(board);
        Assert.Empty(board.LiveCells);
    }

    [Fact]
    public async Task Final_on_block_returns_200_and_stable_board()
    {
        var payload = new BoardStateDocument
        {
            Width = 4,
            Height = 4,
            LiveCells = [
                new CellCoordinate(1, 1), new CellCoordinate(1, 2),
                new CellCoordinate(2, 1), new CellCoordinate(2, 2)
            ]
        };
        var post = await _client.PostAsJsonAsync("/api/boards", payload, JsonOptions);
        var id = (await post.Content.ReadFromJsonAsync<BoardCreatedResponseDto>(JsonOptions))!.Id;

        var final = await _client.PostAsync($"/api/boards/{id}/final?maxIterations=10", null);
        Assert.Equal(HttpStatusCode.OK, final.StatusCode);
        var board = await final.Content.ReadFromJsonAsync<BoardStateDocument>(JsonOptions);
        Assert.NotNull(board);
        Assert.Equal(4, board.LiveCells.Count);
    }

    [Fact]
    public async Task Final_on_blinker_returns_422()
    {
        var payload = new BoardStateDocument
        {
            Width = 5,
            Height = 5,
            LiveCells = [
                new CellCoordinate(2, 1), new CellCoordinate(2, 2), new CellCoordinate(2, 3)
            ]
        };
        var post = await _client.PostAsJsonAsync("/api/boards", payload, JsonOptions);
        var id = (await post.Content.ReadFromJsonAsync<BoardCreatedResponseDto>(JsonOptions))!.Id;

        var final = await _client.PostAsync($"/api/boards/{id}/final?maxIterations=20", null);
        Assert.Equal((HttpStatusCode)422, final.StatusCode);
    }

    private sealed record BoardCreatedResponseDto(Guid Id);
}

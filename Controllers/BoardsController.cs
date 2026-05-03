using ConwayGameOfLife.Models;
using ConwayGameOfLife.Services;
using Microsoft.AspNetCore.Mvc;

namespace ConwayGameOfLife.Controllers;

/// <summary>Conway's Game of Life — board persistence and generation API.</summary>
[ApiController]
[Route("api/[controller]")]
public class BoardsController : ControllerBase
{
    private readonly IBoardService _boards;

    public BoardsController(IBoardService boards)
    {
        _boards = boards;
    }

    /// <summary>Upload a new board; returns its id. Initial pattern is stored as the current generation.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(BoardCreatedResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BoardCreatedResponse>> Create(
        [FromBody] BoardStateDocument body,
        CancellationToken cancellationToken)
    {
        try
        {
            var id = await _boards.CreateBoardAsync(body, cancellationToken);
            return CreatedAtAction(nameof(Get), new { id }, new BoardCreatedResponse(id));
        }
        catch (ArgumentException ex)
        {
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    /// <summary>Get the current stored generation for a board.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BoardStateDocument), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BoardStateDocument>> Get(Guid id, CancellationToken cancellationToken)
    {
        var board = await _boards.GetBoardAsync(id, cancellationToken);
        if (board is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: "Board not found.");
        return board;
    }

    /// <summary>Advance exactly one Conway generation and persist the result.</summary>
    [HttpPost("{id:guid}/next")]
    [ProducesResponseType(typeof(BoardStateDocument), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BoardStateDocument>> Next(Guid id, CancellationToken cancellationToken)
    {
        var board = await _boards.AdvanceOneAsync(id, cancellationToken);
        if (board is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: "Board not found.");
        return board;
    }

    /// <summary>Advance <paramref name="generations"/> steps (0 returns current state unchanged) and persist.</summary>
    [HttpPost("{id:guid}/advance")]
    [ProducesResponseType(typeof(BoardStateDocument), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BoardStateDocument>> Advance(
        Guid id,
        [FromQuery] int generations,
        CancellationToken cancellationToken)
    {
        try
        {
            var board = await _boards.AdvanceByAsync(id, generations, cancellationToken);
            if (board is null)
                return Problem(statusCode: StatusCodes.Status404NotFound, detail: "Board not found.");
            return board;
        }
        catch (ArgumentOutOfRangeException ex)
        {
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    /// <summary>
    /// Run up to <paramref name="maxIterations"/> steps looking for a still-life (two identical consecutive generations).
    /// On success the stable board is persisted; on failure the stored board is unchanged and 422 is returned.
    /// </summary>
    [HttpPost("{id:guid}/final")]
    [ProducesResponseType(typeof(BoardStateDocument), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<BoardStateDocument>> Final(
        Guid id,
        [FromQuery] int maxIterations,
        CancellationToken cancellationToken)
    {
        try
        {
            var (ok, state, error) = await _boards.TryFinalizeAsync(id, maxIterations, cancellationToken);
            if (!ok && error == "Board not found.")
                return Problem(statusCode: StatusCodes.Status404NotFound, detail: error);
            if (!ok)
                return Problem(statusCode: StatusCodes.Status422UnprocessableEntity, detail: error);
            return state!;
        }
        catch (ArgumentOutOfRangeException ex)
        {
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }
}

public sealed record BoardCreatedResponse(Guid Id);

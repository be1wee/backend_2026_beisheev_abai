using Library.Api.Auth;
using Library.Api.DTOs;
using Library.Api.DTOs.Books;
using Library.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/books")]
public class BooksController(BookService bookService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<BookResponse>>> List(
        [FromQuery] BookListQuery query,
        CancellationToken cancellationToken) =>
        Ok(await bookService.ListAsync(query, cancellationToken));

    [HttpPost]
    [Authorize(Roles = Roles.Librarian)]
    public async Task<ActionResult<BookResponse>> Create(
        CreateBookRequest request,
        CancellationToken cancellationToken) =>
        Ok(await bookService.CreateAsync(request, cancellationToken));

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Librarian)]
    public async Task<ActionResult<BookResponse>> Update(
        int id,
        UpdateBookRequest request,
        CancellationToken cancellationToken) =>
        Ok(await bookService.UpdateAsync(id, request, cancellationToken));
}

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.DTOs.Books;

public class BookListQuery
{
    [FromQuery(Name = "search")]
    public string? Search { get; set; }

    [FromQuery(Name = "isbn")]
    public string? Isbn { get; set; }

    [FromQuery(Name = "category_id")]
    public int? CategoryId { get; set; }

    [FromQuery(Name = "author_id")]
    public int? AuthorId { get; set; }

    [FromQuery(Name = "available")]
    public bool? Available { get; set; }

    [FromQuery(Name = "page"), Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [FromQuery(Name = "limit"), Range(1, 100)]
    public int Limit { get; set; } = 20;
}

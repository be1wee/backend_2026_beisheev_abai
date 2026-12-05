using System.ComponentModel.DataAnnotations;

namespace Library.Api.DTOs.Loans;

public record CreateLoanRequest([param: Required] int? BookId);

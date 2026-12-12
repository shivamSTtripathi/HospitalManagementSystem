using Asp.Versioning;
using FluentValidation;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.API.Controllers.V1;

[ApiVersion("1.0")]
[Authorize]
public sealed class AccountsController : BaseApiController
{
    private readonly IAccountsService _accountsService;
    private readonly IValidator<CreateAccountRequest> _accountValidator;
    private readonly IValidator<CreateJournalEntryRequest> _journalValidator;

    public AccountsController(
        IAccountsService accountsService,
        IValidator<CreateAccountRequest> accountValidator,
        IValidator<CreateJournalEntryRequest> journalValidator)
    {
        _accountsService = accountsService;
        _accountValidator = accountValidator;
        _journalValidator = journalValidator;
    }

    [HttpPost("initialize/{hospitalId:guid}")]
    [HasPermission("Accounts.Account.Manage")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AccountDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AccountDto>>>> InitializeDefaultChart(
        Guid hospitalId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _accountsService.InitializeDefaultAccountsAsync(hospitalId, cancellationToken), "Standard chart of accounts initialized.");
    }

    [HttpGet("chart")]
    [HasPermission("Accounts.Account.View")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AccountDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AccountDto>>>> GetAccounts(
        [FromQuery] Guid? hospitalId,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _accountsService.GetAccountsAsync(hospitalId, cancellationToken), "Chart of accounts retrieved.");
    }

    [HttpPost("chart")]
    [HasPermission("Accounts.Account.Manage")]
    [ProducesResponseType(typeof(ApiResponse<AccountDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<AccountDto>>> CreateAccount(
        [FromBody] CreateAccountRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_accountValidator, request, cancellationToken);
        var created = await _accountsService.CreateAccountAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetAccounts), new { hospitalId = created.HospitalId }, created, "GL account created.");
    }

    [HttpGet("journals")]
    [HasPermission("Accounts.Journal.View")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<JournalEntryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<JournalEntryDto>>>> GetJournals(
        [FromQuery] JournalListQuery query,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _accountsService.GetJournalEntriesAsync(query, cancellationToken), "General ledger journals retrieved.");
    }

    [HttpPost("journals")]
    [HasPermission("Accounts.Journal.Post")]
    [ProducesResponseType(typeof(ApiResponse<JournalEntryDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<JournalEntryDto>>> PostJournal(
        [FromBody] CreateJournalEntryRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(_journalValidator, request, cancellationToken);
        var created = await _accountsService.PostJournalEntryAsync(request, cancellationToken);
        return CreatedResponse(nameof(GetJournals), new { hospitalId = created.HospitalId }, created, "Double-entry journal posted.");
    }

    [HttpGet("reports/trial-balance")]
    [HasPermission("Reports.Financial.View")]
    [ProducesResponseType(typeof(ApiResponse<TrialBalanceReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<TrialBalanceReportDto>>> GetTrialBalance(
        [FromQuery] Guid hospitalId,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _accountsService.GetTrialBalanceAsync(hospitalId, fromDate, toDate, cancellationToken), "Trial balance generated.");
    }

    [HttpGet("reports/financial-statements")]
    [HasPermission("Reports.Financial.View")]
    [ProducesResponseType(typeof(ApiResponse<FinancialStatementsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<FinancialStatementsDto>>> GetFinancialStatements(
        [FromQuery] Guid hospitalId,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        CancellationToken cancellationToken)
    {
        return SuccessResponse(await _accountsService.GetFinancialStatementsAsync(hospitalId, fromDate, toDate, cancellationToken), "Financial statements generated.");
    }
}

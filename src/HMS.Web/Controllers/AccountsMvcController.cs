using FluentValidation;
using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Infrastructure.Security;
using HMS.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Controllers;

[Authorize]
public sealed class AccountsController : Controller
{
    private readonly IAccountsService _accountsService;
    private readonly IHospitalService _hospitalService;
    private readonly IValidator<CreateAccountRequest> _accountValidator;
    private readonly IValidator<CreateJournalEntryRequest> _journalValidator;

    public AccountsController(
        IAccountsService accountsService,
        IHospitalService hospitalService,
        IValidator<CreateAccountRequest> accountValidator,
        IValidator<CreateJournalEntryRequest> journalValidator)
    {
        _accountsService = accountsService;
        _hospitalService = hospitalService;
        _accountValidator = accountValidator;
        _journalValidator = journalValidator;
    }

    [HttpGet]
    [HasPermission("Accounts.Account.View")]
    public async Task<IActionResult> Index(Guid? hospitalId, CancellationToken cancellationToken)
    {
        var hospitals = (await _hospitalService.GetHospitalsAsync(new HospitalListQuery { IsActive = true, PageSize = 100 }, cancellationToken)).Items;
        var selectedHospitalId = hospitalId ?? hospitals.FirstOrDefault()?.Id;

        var accounts = await _accountsService.GetAccountsAsync(selectedHospitalId, cancellationToken);
        var journals = await _accountsService.GetJournalEntriesAsync(new JournalListQuery { HospitalId = selectedHospitalId, PageSize = 30 }, cancellationToken);

        TrialBalanceReportDto? tb = null;
        FinancialStatementsDto? fs = null;
        if (selectedHospitalId.HasValue && selectedHospitalId.Value != Guid.Empty)
        {
            tb = await _accountsService.GetTrialBalanceAsync(selectedHospitalId.Value, null, null, cancellationToken);
            fs = await _accountsService.GetFinancialStatementsAsync(selectedHospitalId.Value, null, null, cancellationToken);
        }

        return View(new AccountsIndexViewModel
        {
            HospitalId = selectedHospitalId,
            Hospitals = hospitals,
            Accounts = accounts,
            Journals = journals,
            TrialBalance = tb,
            Statements = fs,
            CreateAccount = new CreateAccountRequest { HospitalId = selectedHospitalId ?? Guid.Empty },
            PostJournal = new CreateJournalEntryRequest { HospitalId = selectedHospitalId ?? Guid.Empty }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Accounts.Account.Manage")]
    public async Task<IActionResult> InitializeChart(Guid hospitalId, CancellationToken cancellationToken)
    {
        try
        {
            await _accountsService.InitializeDefaultAccountsAsync(hospitalId, cancellationToken);
            TempData["Success"] = "Standard Chart of Accounts initialized.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { hospitalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Accounts.Account.Manage")]
    public async Task<IActionResult> CreateAccount(CreateAccountRequest request, CancellationToken cancellationToken)
    {
        var val = await _accountValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId });
        }

        try
        {
            var created = await _accountsService.CreateAccountAsync(request, cancellationToken);
            TempData["Success"] = $"GL account {created.Code} ({created.Name}) created.";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [HasPermission("Accounts.Journal.Post")]
    public async Task<IActionResult> PostJournal(CreateJournalEntryRequest request, CancellationToken cancellationToken)
    {
        request.Lines = request.Lines.Where(l => l.AccountId != Guid.Empty && (l.DebitAmount > 0m || l.CreditAmount > 0m)).ToList();
        var val = await _journalValidator.ValidateAsync(request, cancellationToken);
        if (!val.IsValid)
        {
            TempData["Error"] = string.Join(" | ", val.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId });
        }

        try
        {
            var posted = await _accountsService.PostJournalEntryAsync(request, cancellationToken);
            TempData["Success"] = $"Journal {posted.JournalNumber} posted ({posted.TotalDebit:N2}).";
        }
        catch (AppException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { hospitalId = request.HospitalId });
    }
}

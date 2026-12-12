using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Billing;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase8;

public sealed class BillingService : IBillingService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly ITransactionExecutor _txExecutor;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTime;

    public BillingService(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUser,
        ITenantScopeService tenantScope,
        INumberSequenceService sequenceService,
        ITransactionExecutor txExecutor,
        IAuditService auditService,
        IDateTimeProvider dateTime)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _tenantScope = tenantScope;
        _sequenceService = sequenceService;
        _txExecutor = txExecutor;
        _auditService = auditService;
        _dateTime = dateTime;
    }

    public async Task<IReadOnlyList<TaxConfigurationDto>> GetTaxesAsync(Guid? hospitalId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.TaxConfigurations.AsNoTracking().AsQueryable();
        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(t => allowed.Contains(t.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListTaxConfigurations", cancellationToken);
            q = q.Where(t => t.HospitalId == hospitalId.Value);
        }

        return await q.OrderBy(t => t.Code)
            .Select(t => new TaxConfigurationDto
            {
                Id = t.Id,
                HospitalId = t.HospitalId,
                Code = t.Code,
                Name = t.Name,
                RatePercentage = t.RatePercentage,
                AppliesToCategory = t.AppliesToCategory,
                IsDefault = t.IsDefault,
                IsActive = t.IsActive
            }).ToListAsync(cancellationToken);
    }

    public async Task<TaxConfigurationDto> CreateTaxAsync(CreateTaxConfigurationRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateTaxConfiguration", cancellationToken);
        var code = request.Code.Trim().ToUpperInvariant();

        if (await _dbContext.TaxConfigurations.AnyAsync(t => t.HospitalId == request.HospitalId && t.Code == code, cancellationToken))
            throw new ConflictException($"Tax configuration '{code}' already exists in this hospital.", "DUPLICATE_TAX_CODE");

        var entity = new TaxConfiguration
        {
            HospitalId = request.HospitalId,
            Code = code,
            Name = request.Name.Trim(),
            RatePercentage = request.RatePercentage,
            AppliesToCategory = request.AppliesToCategory,
            IsDefault = request.IsDefault,
            IsActive = true
        };

        _dbContext.TaxConfigurations.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "BILLING", "TAX_CONFIGURATION_CREATED", "TaxConfiguration", entity.Id.ToString(),
            $"Created tax {entity.Code} ({entity.RatePercentage}%)",
            AuditActionStatus.Success, hospitalId: request.HospitalId, cancellationToken: cancellationToken);

        return new TaxConfigurationDto
        {
            Id = entity.Id,
            HospitalId = entity.HospitalId,
            Code = entity.Code,
            Name = entity.Name,
            RatePercentage = entity.RatePercentage,
            AppliesToCategory = entity.AppliesToCategory,
            IsDefault = entity.IsDefault,
            IsActive = entity.IsActive
        };
    }

    public async Task<IReadOnlyList<BillingPackageDto>> GetPackagesAsync(Guid? hospitalId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.BillingPackages.AsNoTracking()
            .Include(p => p.TaxConfiguration)
            .Include(p => p.Items)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(p => allowed.Contains(p.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListBillingPackages", cancellationToken);
            q = q.Where(p => p.HospitalId == hospitalId.Value);
        }

        var rows = await q.OrderBy(p => p.Name).ToListAsync(cancellationToken);
        return rows.Select(p => new BillingPackageDto
        {
            Id = p.Id,
            HospitalId = p.HospitalId,
            Code = p.Code,
            Name = p.Name,
            Category = p.Category,
            PackagePrice = p.PackagePrice,
            TaxConfigurationId = p.TaxConfigurationId,
            TaxName = p.TaxConfiguration?.Name,
            TaxRatePercentage = p.TaxConfiguration?.RatePercentage,
            Description = p.Description,
            IsActive = p.IsActive,
            Items = p.Items.Select(i => new BillingPackageItemDto
            {
                Id = i.Id,
                ServiceCode = i.ServiceCode,
                Description = i.Description,
                DefaultQuantity = i.DefaultQuantity,
                AllocatedAmount = i.AllocatedAmount
            }).ToList()
        }).ToList();
    }

    public async Task<BillingPackageDto> CreatePackageAsync(CreateBillingPackageRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateBillingPackage", cancellationToken);
        var code = request.Code.Trim().ToUpperInvariant();

        if (await _dbContext.BillingPackages.AnyAsync(p => p.HospitalId == request.HospitalId && p.Code == code, cancellationToken))
            throw new ConflictException($"Billing package '{code}' already exists in this hospital.", "DUPLICATE_PACKAGE_CODE");

        TaxConfiguration? tax = null;
        if (request.TaxConfigurationId.HasValue)
        {
            tax = await _dbContext.TaxConfigurations.AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == request.TaxConfigurationId.Value && t.HospitalId == request.HospitalId && t.IsActive, cancellationToken)
                ?? throw new ValidationAppException(["Tax configuration not found or inactive."]);
        }

        var pkg = new BillingPackage
        {
            HospitalId = request.HospitalId,
            Code = code,
            Name = request.Name.Trim(),
            Category = request.Category,
            PackagePrice = request.PackagePrice,
            TaxConfigurationId = tax?.Id,
            Description = request.Description?.Trim(),
            IsActive = true
        };

        foreach (var line in request.Items)
        {
            pkg.Items.Add(new BillingPackageItem
            {
                ServiceCode = line.ServiceCode.Trim().ToUpperInvariant(),
                Description = line.Description.Trim(),
                DefaultQuantity = line.DefaultQuantity,
                AllocatedAmount = line.AllocatedAmount
            });
        }

        _dbContext.BillingPackages.Add(pkg);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return (await GetPackagesAsync(request.HospitalId, cancellationToken)).First(p => p.Id == pkg.Id);
    }

    public async Task<PagedResult<InvoiceDto>> GetInvoicesAsync(InvoiceListQuery query, CancellationToken cancellationToken = default)
    {
        var q = BaseInvoiceQuery();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(i => allowed.Contains(i.HospitalId));
        }

        if (query.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ListInvoices", cancellationToken);
            q = q.Where(i => i.HospitalId == query.HospitalId.Value);
        }
        if (query.BranchId.HasValue) q = q.Where(i => i.BranchId == query.BranchId.Value);
        if (query.PatientId.HasValue) q = q.Where(i => i.PatientId == query.PatientId.Value);
        if (query.Category.HasValue) q = q.Where(i => i.Category == query.Category.Value);
        if (query.Status.HasValue) q = q.Where(i => i.Status == query.Status.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(i => i.InvoiceNumber.Contains(s) || i.Patient.FullName.Contains(s) || i.Patient.RegistrationNumber.Contains(s));
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(i => i.InvoiceDateUtc)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<InvoiceDto>
        {
            Items = items.Select(MapInvoiceDto).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<InvoiceDto> GetInvoiceByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var invoice = await BaseInvoiceQuery().FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new NotFoundException("Invoice", id);

        await _tenantScope.EnsureHospitalAccessAsync(invoice.HospitalId, "ViewInvoice", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(invoice.HospitalId, invoice.BranchId, "ViewInvoice", cancellationToken);
        return MapInvoiceDto(invoice);
    }

    public async Task<InvoiceDto> CreateInvoiceAsync(CreateInvoiceRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateInvoice", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "CreateInvoice", cancellationToken);

        var invoiceId = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var hospital = await _dbContext.Hospitals.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == request.HospitalId && h.IsActive, ct)
                ?? throw new ValidationAppException(["Hospital not found or inactive."]);

            var branchOk = await _dbContext.HospitalBranches.AnyAsync(b => b.Id == request.BranchId && b.HospitalId == request.HospitalId && b.IsActive, ct);
            if (!branchOk) throw new ValidationAppException(["Branch not found or inactive."]);

            var patientOk = await _dbContext.Patients.AnyAsync(p => p.Id == request.PatientId && p.HospitalId == request.HospitalId && p.IsActive, ct);
            if (!patientOk) throw new ValidationAppException(["Patient not found or inactive."]);

            TaxConfiguration? headerTax = null;
            if (request.TaxConfigurationId.HasValue)
            {
                headerTax = await _dbContext.TaxConfigurations.AsNoTracking()
                    .FirstOrDefaultAsync(t => t.Id == request.TaxConfigurationId.Value && t.HospitalId == request.HospitalId && t.IsActive, ct)
                    ?? throw new ValidationAppException(["Tax configuration not found."]);
            }

            var lineInputs = request.Items.ToList();
            if (request.BillingPackageId.HasValue)
            {
                var pkg = await _dbContext.BillingPackages.AsNoTracking()
                    .Include(p => p.TaxConfiguration)
                    .Include(p => p.Items)
                    .FirstOrDefaultAsync(p => p.Id == request.BillingPackageId.Value && p.HospitalId == request.HospitalId && p.IsActive, ct)
                    ?? throw new ValidationAppException(["Billing package not found or inactive."]);

                var pkgTaxRate = headerTax?.RatePercentage ?? pkg.TaxConfiguration?.RatePercentage ?? 0m;
                if (pkg.Items.Count > 0)
                {
                    foreach (var pItem in pkg.Items)
                    {
                        lineInputs.Add(new InvoiceLineInput
                        {
                            ServiceType = "Package",
                            ReferenceEntityId = pkg.Id,
                            ServiceCode = pItem.ServiceCode,
                            Description = $"{pkg.Name} - {pItem.Description}",
                            Quantity = pItem.DefaultQuantity,
                            UnitPrice = pItem.DefaultQuantity > 0 ? Math.Round(pItem.AllocatedAmount / pItem.DefaultQuantity, 2) : pItem.AllocatedAmount,
                            TaxRatePercentage = pkgTaxRate
                        });
                    }
                }
                else
                {
                    lineInputs.Add(new InvoiceLineInput
                    {
                        ServiceType = "Package",
                        ReferenceEntityId = pkg.Id,
                        ServiceCode = pkg.Code,
                        Description = pkg.Name,
                        Quantity = 1m,
                        UnitPrice = pkg.PackagePrice,
                        TaxRatePercentage = pkgTaxRate
                    });
                }
            }

            if (lineInputs.Count == 0)
                throw new ValidationAppException(["Invoice must contain at least one charge line."]);

            var now = _dateTime.UtcNow;
            var dateScope = now.ToString("yyyyMMdd");
            var invoiceNumber = await _sequenceService.NextFormattedNumberAsync(
                request.HospitalId, "BILL_INVOICE_NO", $"{hospital.Code}-INV-{dateScope}", dateScope, padWidth: 5, ct);

            var invoice = new Invoice
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                InvoiceNumber = invoiceNumber,
                Category = request.Category,
                PatientId = request.PatientId,
                OpdRegistrationId = request.OpdRegistrationId,
                AdmissionId = request.AdmissionId,
                PharmacySaleId = request.PharmacySaleId,
                LabOrderId = request.LabOrderId,
                RadiologyOrderId = request.RadiologyOrderId,
                BillingPackageId = request.BillingPackageId,
                Status = InvoiceStatus.Draft,
                InvoiceDateUtc = now,
                DueDateUtc = request.DueDateUtc,
                Notes = request.Notes?.Trim()
            };

            decimal subTotal = 0m;
            decimal totalTax = 0m;

            foreach (var l in lineInputs)
            {
                var taxRate = l.TaxRatePercentage > 0m ? l.TaxRatePercentage : (headerTax?.RatePercentage ?? 0m);
                var baseAmt = Math.Round(l.Quantity * l.UnitPrice, 2);
                var lineTax = Math.Round(baseAmt * (taxRate / 100m), 2);
                var lineTotal = baseAmt + lineTax;

                subTotal += baseAmt;
                totalTax += lineTax;

                invoice.Items.Add(new InvoiceItem
                {
                    ServiceType = l.ServiceType.Trim(),
                    ReferenceEntityId = l.ReferenceEntityId,
                    ServiceCode = l.ServiceCode.Trim().ToUpperInvariant(),
                    Description = l.Description.Trim(),
                    Quantity = l.Quantity,
                    UnitPrice = l.UnitPrice,
                    TaxRatePercentage = taxRate,
                    TaxAmount = lineTax,
                    DiscountAmount = 0m,
                    LineTotal = lineTotal
                });
            }

            invoice.SubTotal = subTotal;
            invoice.TaxAmount = totalTax;
            invoice.DiscountAmount = 0m;
            invoice.TotalAmount = subTotal + totalTax;
            invoice.BalanceDue = invoice.TotalAmount;

            _dbContext.Invoices.Add(invoice);
            await _dbContext.SaveChangesAsync(ct);
            return invoice.Id;
        }, cancellationToken);

        var created = await GetInvoiceByIdAsync(invoiceId, cancellationToken);
        await _auditService.LogAuditAsync(
            "BILLING", "INVOICE_CREATED", "Invoice", created.Id.ToString(),
            $"Drafted {created.Category} invoice {created.InvoiceNumber} (Total {created.TotalAmount:N2})",
            AuditActionStatus.Success, hospitalId: created.HospitalId, branchId: created.BranchId, cancellationToken: cancellationToken);

        return created;
    }

    public async Task<InvoiceDto> GenerateEncounterInvoiceAsync(
        GenerateEncounterInvoiceRequest request,
        CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "GenerateEncounterInvoice", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "GenerateEncounterInvoice", cancellationToken);

        var lines = new List<InvoiceLineInput>();
        var now = _dateTime.UtcNow;

        if (request.OpdRegistrationId.HasValue)
        {
            var opd = await _dbContext.OpdRegistrations.AsNoTracking()
                .Include(o => o.Doctor)
                .FirstOrDefaultAsync(o => o.Id == request.OpdRegistrationId.Value && o.HospitalId == request.HospitalId, cancellationToken)
                ?? throw new ValidationAppException(["OPD registration not found in this hospital."]);

            if (opd.PatientId != request.PatientId)
                throw new ValidationAppException(["OPD registration does not belong to the specified patient."]);

            lines.Add(new InvoiceLineInput
            {
                ServiceType = "OPD Consultation",
                ReferenceEntityId = opd.Id,
                ServiceCode = "OPD-CONS",
                Description = $"OPD Consultation ({opd.OpdNumber}) - {opd.Doctor.FullName}",
                Quantity = 1m,
                UnitPrice = opd.ConsultationFee
            });
        }

        if (request.AdmissionId.HasValue)
        {
            var adm = await _dbContext.Admissions.AsNoTracking()
                .Include(a => a.BedAssignments).ThenInclude(ba => ba.Bed)
                .FirstOrDefaultAsync(a => a.Id == request.AdmissionId.Value && a.HospitalId == request.HospitalId, cancellationToken)
                ?? throw new ValidationAppException(["Admission not found in this hospital."]);

            if (adm.PatientId != request.PatientId)
                throw new ValidationAppException(["Admission does not belong to the specified patient."]);

            foreach (var ba in adm.BedAssignments)
            {
                var endUtc = ba.ReleasedAtUtc ?? now;
                var days = Math.Max(1, (int)Math.Ceiling((endUtc - ba.AssignedAtUtc).TotalDays));
                lines.Add(new InvoiceLineInput
                {
                    ServiceType = "IPD Bed Charges",
                    ReferenceEntityId = ba.Id,
                    ServiceCode = $"BED-{ba.Bed.BedNumber}",
                    Description = $"Inpatient Bed {ba.Bed.BedNumber} ({ba.Bed.BedCategory}) x {days} day(s)",
                    Quantity = days,
                    UnitPrice = ba.Bed.DailyRate
                });
            }
        }

        if (request.LabOrderId.HasValue)
        {
            var lab = await _dbContext.LabOrders.AsNoTracking()
                .Include(l => l.Items)
                .FirstOrDefaultAsync(l => l.Id == request.LabOrderId.Value && l.HospitalId == request.HospitalId, cancellationToken)
                ?? throw new ValidationAppException(["Lab order not found in this hospital."]);

            if (lab.PatientId != request.PatientId)
                throw new ValidationAppException(["Lab order does not belong to the specified patient."]);

            foreach (var item in lab.Items.Where(i => i.SampleStatus != LabSampleStatus.Rejected))
            {
                lines.Add(new InvoiceLineInput
                {
                    ServiceType = "Laboratory",
                    ReferenceEntityId = item.Id,
                    ServiceCode = item.TestCode,
                    Description = $"Lab Test: {item.TestName} ({lab.OrderNumber})",
                    Quantity = 1m,
                    UnitPrice = item.UnitPrice
                });
            }
        }

        if (request.RadiologyOrderId.HasValue)
        {
            var rad = await _dbContext.RadiologyOrders.AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == request.RadiologyOrderId.Value && r.HospitalId == request.HospitalId, cancellationToken)
                ?? throw new ValidationAppException(["Radiology order not found in this hospital."]);

            if (rad.PatientId != request.PatientId)
                throw new ValidationAppException(["Radiology order does not belong to the specified patient."]);

            lines.Add(new InvoiceLineInput
            {
                ServiceType = "Radiology",
                ReferenceEntityId = rad.Id,
                ServiceCode = rad.Modality.ToUpperInvariant(),
                Description = $"Radiology: {rad.ProcedureName} ({rad.OrderNumber})",
                Quantity = 1m,
                UnitPrice = rad.Price
            });
        }

        if (request.PharmacySaleId.HasValue)
        {
            var sale = await _dbContext.PharmacySales.AsNoTracking()
                .Include(s => s.Items)
                .FirstOrDefaultAsync(s => s.Id == request.PharmacySaleId.Value && s.HospitalId == request.HospitalId, cancellationToken)
                ?? throw new ValidationAppException(["Pharmacy sale not found in this hospital."]);

            foreach (var item in sale.Items.Where(i => i.Quantity - i.ReturnedQuantity > 0))
            {
                var billableQty = item.Quantity - item.ReturnedQuantity;
                lines.Add(new InvoiceLineInput
                {
                    ServiceType = "Pharmacy",
                    ReferenceEntityId = item.Id,
                    ServiceCode = item.BatchNumber,
                    Description = $"{item.MedicineName} (Batch {item.BatchNumber})",
                    Quantity = billableQty,
                    UnitPrice = item.UnitPrice
                });
            }
        }

        if (lines.Count == 0)
            throw new ConflictException("No billable charges were found on the selected encounter or order.", "NO_BILLABLE_CHARGES");

        return await CreateInvoiceAsync(new CreateInvoiceRequest
        {
            HospitalId = request.HospitalId,
            BranchId = request.BranchId,
            PatientId = request.PatientId,
            Category = request.Category,
            OpdRegistrationId = request.OpdRegistrationId,
            AdmissionId = request.AdmissionId,
            LabOrderId = request.LabOrderId,
            RadiologyOrderId = request.RadiologyOrderId,
            PharmacySaleId = request.PharmacySaleId,
            TaxConfigurationId = request.TaxConfigurationId,
            Notes = request.Notes
        }.WithItems(lines), cancellationToken);
    }

    public async Task<InvoiceDto> ApplyDiscountAsync(Guid invoiceId, ApplyInvoiceDiscountRequest request, CancellationToken cancellationToken = default)
    {
        var preview = await _dbContext.Invoices.AsNoTracking().FirstOrDefaultAsync(i => i.Id == invoiceId, cancellationToken)
            ?? throw new NotFoundException("Invoice", invoiceId);

        await _tenantScope.EnsureHospitalAccessAsync(preview.HospitalId, "ApplyInvoiceDiscount", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(preview.HospitalId, preview.BranchId, "ApplyInvoiceDiscount", cancellationToken);

        await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var invoice = await _dbContext.Invoices
                .Include(i => i.Items)
                .FirstOrDefaultAsync(i => i.Id == invoiceId, ct)
                ?? throw new NotFoundException("Invoice", invoiceId);

            if (invoice.Status != InvoiceStatus.Draft)
                throw new ConflictException($"Discounts can only be modified while the invoice is in Draft status (current: {invoice.Status}).", "INVOICE_NOT_DRAFT");

            if (request.DiscountAmount > invoice.SubTotal)
                throw new ValidationAppException([$"Discount ({request.DiscountAmount:N2}) cannot exceed invoice subtotal ({invoice.SubTotal:N2})."]);

            var taxableRatio = invoice.SubTotal > 0m ? (invoice.SubTotal - request.DiscountAmount) / invoice.SubTotal : 1m;
            decimal recomputedTax = 0m;
            foreach (var item in invoice.Items)
            {
                var lineBase = Math.Round(item.Quantity * item.UnitPrice, 2);
                var discountedLine = Math.Round(lineBase * taxableRatio, 2);
                item.DiscountAmount = lineBase - discountedLine;
                item.TaxAmount = Math.Round(discountedLine * (item.TaxRatePercentage / 100m), 2);
                item.LineTotal = discountedLine + item.TaxAmount;
                recomputedTax += item.TaxAmount;
            }

            invoice.DiscountAmount = Math.Round(request.DiscountAmount, 2);
            invoice.TaxAmount = recomputedTax;
            invoice.TotalAmount = (invoice.SubTotal - invoice.DiscountAmount) + invoice.TaxAmount;
            invoice.BalanceDue = Math.Max(0m, invoice.TotalAmount - invoice.PaidAmount);
            invoice.DiscountApprovedBy = _currentUser.UserName ?? _currentUser.UserId;
            invoice.Notes = string.IsNullOrWhiteSpace(invoice.Notes)
                ? $"Discount approved: {request.Reason.Trim()}"
                : $"{invoice.Notes} | Discount approved: {request.Reason.Trim()}";

            await _dbContext.SaveChangesAsync(ct);
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "BILLING", "INVOICE_DISCOUNT_APPROVED", "Invoice", preview.Id.ToString(),
            $"Approved discount of {request.DiscountAmount:N2} on {preview.InvoiceNumber}: {request.Reason}",
            AuditActionStatus.Success, hospitalId: preview.HospitalId, branchId: preview.BranchId, cancellationToken: cancellationToken);

        return await GetInvoiceByIdAsync(invoiceId, cancellationToken);
    }

    public async Task<InvoiceDto> ApproveInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken = default)
    {
        var preview = await _dbContext.Invoices.AsNoTracking().FirstOrDefaultAsync(i => i.Id == invoiceId, cancellationToken)
            ?? throw new NotFoundException("Invoice", invoiceId);

        await _tenantScope.EnsureHospitalAccessAsync(preview.HospitalId, "ApproveInvoice", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(preview.HospitalId, preview.BranchId, "ApproveInvoice", cancellationToken);

        var now = _dateTime.UtcNow;
        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

        await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var invoice = await _dbContext.Invoices.FirstOrDefaultAsync(i => i.Id == invoiceId, ct)
                ?? throw new NotFoundException("Invoice", invoiceId);

            if (invoice.Status != InvoiceStatus.Draft)
                throw new ConflictException($"Invoice '{invoice.InvoiceNumber}' is already {invoice.Status}.", "INVOICE_ALREADY_PROCESSED");

            invoice.Status = invoice.BalanceDue <= 0m ? InvoiceStatus.Paid : InvoiceStatus.Approved;
            invoice.ApprovedAtUtc = now;
            invoice.ApprovedBy = actor;

            var netRevenue = Math.Round(invoice.SubTotal - invoice.DiscountAmount, 2);
            await AccountingLedgerHelper.PostBalancedEntryAsync(
                _dbContext, _sequenceService,
                invoice.HospitalId, invoice.BranchId,
                "Invoice", invoice.Id, invoice.InvoiceNumber,
                $"Recognize {invoice.Category} billing revenue for {invoice.InvoiceNumber}",
                [
                    ("1100", invoice.TotalAmount, 0m, $"AR - {invoice.InvoiceNumber}"),
                    ("4000", 0m, netRevenue, $"Revenue - {invoice.InvoiceNumber}"),
                    ("2200", 0m, invoice.TaxAmount, $"Tax - {invoice.InvoiceNumber}")
                ],
                now, actor, ct);

            await _dbContext.SaveChangesAsync(ct);
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "BILLING", "INVOICE_APPROVED", "Invoice", preview.Id.ToString(),
            $"Approved invoice {preview.InvoiceNumber} (Total {preview.TotalAmount:N2})",
            AuditActionStatus.Success, hospitalId: preview.HospitalId, branchId: preview.BranchId, cancellationToken: cancellationToken);

        return await GetInvoiceByIdAsync(invoiceId, cancellationToken);
    }

    public async Task<InvoiceDto> CancelInvoiceAsync(Guid invoiceId, CancelInvoiceRequest request, CancellationToken cancellationToken = default)
    {
        var preview = await _dbContext.Invoices.AsNoTracking().FirstOrDefaultAsync(i => i.Id == invoiceId, cancellationToken)
            ?? throw new NotFoundException("Invoice", invoiceId);

        await _tenantScope.EnsureHospitalAccessAsync(preview.HospitalId, "CancelInvoice", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(preview.HospitalId, preview.BranchId, "CancelInvoice", cancellationToken);

        var now = _dateTime.UtcNow;
        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

        await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var invoice = await _dbContext.Invoices.FirstOrDefaultAsync(i => i.Id == invoiceId, ct)
                ?? throw new NotFoundException("Invoice", invoiceId);

            if (invoice.Status == InvoiceStatus.Cancelled)
                throw new ConflictException($"Invoice '{invoice.InvoiceNumber}' is already cancelled.");

            if (invoice.PaidAmount - invoice.RefundedAmount > 0m)
                throw new ConflictException($"Cannot cancel invoice '{invoice.InvoiceNumber}' while net payments remain unrefunded.", "INVOICE_HAS_PAYMENTS");

            var wasApproved = invoice.Status != InvoiceStatus.Draft;
            invoice.Status = InvoiceStatus.Cancelled;
            invoice.BalanceDue = 0m;
            invoice.CancelledAtUtc = now;
            invoice.CancellationReason = request.Reason.Trim();

            if (wasApproved)
            {
                var netRevenue = Math.Round(invoice.SubTotal - invoice.DiscountAmount, 2);
                await AccountingLedgerHelper.PostBalancedEntryAsync(
                    _dbContext, _sequenceService,
                    invoice.HospitalId, invoice.BranchId,
                    "InvoiceCancellation", invoice.Id, invoice.InvoiceNumber,
                    $"Reverse revenue for cancelled invoice {invoice.InvoiceNumber}: {invoice.CancellationReason}",
                    [
                        ("4000", netRevenue, 0m, $"Reverse Revenue - {invoice.InvoiceNumber}"),
                        ("2200", invoice.TaxAmount, 0m, $"Reverse Tax - {invoice.InvoiceNumber}"),
                        ("1100", 0m, invoice.TotalAmount, $"Reverse AR - {invoice.InvoiceNumber}")
                    ],
                    now, actor, ct);
            }

            await _dbContext.SaveChangesAsync(ct);
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "BILLING", "INVOICE_CANCELLED", "Invoice", preview.Id.ToString(),
            $"Cancelled invoice {preview.InvoiceNumber}: {request.Reason}",
            AuditActionStatus.Success, hospitalId: preview.HospitalId, branchId: preview.BranchId, cancellationToken: cancellationToken);

        return await GetInvoiceByIdAsync(invoiceId, cancellationToken);
    }

    public async Task<IReadOnlyList<PatientDepositDto>> GetPatientDepositsAsync(
        Guid? hospitalId,
        Guid? patientId,
        CancellationToken cancellationToken = default)
    {
        var q = _dbContext.PatientDeposits.AsNoTracking()
            .Include(d => d.Branch)
            .Include(d => d.Patient)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(d => allowed.Contains(d.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListPatientDeposits", cancellationToken);
            q = q.Where(d => d.HospitalId == hospitalId.Value);
        }

        if (patientId.HasValue) q = q.Where(d => d.PatientId == patientId.Value);

        var rows = await q.OrderByDescending(d => d.ReceivedAtUtc).ToListAsync(cancellationToken);
        return rows.Select(d => new PatientDepositDto
        {
            Id = d.Id,
            HospitalId = d.HospitalId,
            BranchId = d.BranchId,
            BranchName = d.Branch.Name,
            PatientId = d.PatientId,
            PatientName = d.Patient.FullName,
            AdmissionId = d.AdmissionId,
            DepositNumber = d.DepositNumber,
            InitialAmount = d.InitialAmount,
            RemainingBalance = d.RemainingBalance,
            PaymentMethod = d.PaymentMethod,
            ReferenceNumber = d.ReferenceNumber,
            ReceivedAtUtc = d.ReceivedAtUtc,
            ReceivedBy = d.ReceivedBy
        }).ToList();
    }

    public async Task<PatientDepositDto> ReceiveDepositAsync(ReceivePatientDepositRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "ReceivePatientDeposit", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId, "ReceivePatientDeposit", cancellationToken);

        if (request.PaymentMethod == PaymentMethod.AdvanceDeposit)
            throw new ValidationAppException(["Cannot fund an advance deposit using another advance deposit."]);

        var now = _dateTime.UtcNow;
        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

        var depositId = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var hospital = await _dbContext.Hospitals.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == request.HospitalId && h.IsActive, ct)
                ?? throw new ValidationAppException(["Hospital not found or inactive."]);

            var branchOk = await _dbContext.HospitalBranches.AnyAsync(b => b.Id == request.BranchId && b.HospitalId == request.HospitalId && b.IsActive, ct);
            if (!branchOk) throw new ValidationAppException(["Branch not found or inactive."]);

            var patientOk = await _dbContext.Patients.AnyAsync(p => p.Id == request.PatientId && p.HospitalId == request.HospitalId && p.IsActive, ct);
            if (!patientOk) throw new ValidationAppException(["Patient not found or inactive."]);

            var dateScope = now.ToString("yyyyMMdd");
            var depNo = await _sequenceService.NextFormattedNumberAsync(
                request.HospitalId, "BILL_DEPOSIT_NO", $"{hospital.Code}-DEP-{dateScope}", dateScope, padWidth: 5, ct);
            var recNo = await _sequenceService.NextFormattedNumberAsync(
                request.HospitalId, "BILL_RECEIPT_NO", $"{hospital.Code}-RCP-{dateScope}", dateScope, padWidth: 5, ct);

            var amt = Math.Round(request.Amount, 2);
            var deposit = new PatientDeposit
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                PatientId = request.PatientId,
                AdmissionId = request.AdmissionId,
                DepositNumber = depNo,
                InitialAmount = amt,
                RemainingBalance = amt,
                PaymentMethod = request.PaymentMethod,
                ReferenceNumber = request.ReferenceNumber?.Trim(),
                ReceivedAtUtc = now,
                ReceivedBy = actor,
                Notes = request.Notes?.Trim()
            };

            _dbContext.PatientDeposits.Add(deposit);
            _dbContext.PaymentTransactions.Add(new PaymentTransaction
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                PatientId = request.PatientId,
                PatientDeposit = deposit,
                ReceiptNumber = recNo,
                TransactionType = PaymentTransactionType.AdvanceDeposit,
                PaymentMethod = request.PaymentMethod,
                Amount = amt,
                TransactionDateUtc = now,
                ReferenceNumber = request.ReferenceNumber?.Trim(),
                Notes = request.Notes?.Trim(),
                ProcessedBy = actor
            });

            var debitAccount = request.PaymentMethod == PaymentMethod.Cash ? "1000" : "1010";
            await AccountingLedgerHelper.PostBalancedEntryAsync(
                _dbContext, _sequenceService,
                request.HospitalId, request.BranchId,
                "PatientDeposit", deposit.Id, depNo,
                $"Patient advance deposit {depNo} received ({request.PaymentMethod})",
                [
                    (debitAccount, amt, 0m, $"Cash/Bank - {depNo}"),
                    ("2100", 0m, amt, $"Advance Liability - {depNo}")
                ],
                now, actor, ct);

            await _dbContext.SaveChangesAsync(ct);
            return deposit.Id;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "BILLING", "PATIENT_DEPOSIT_RECEIVED", "PatientDeposit", depositId.ToString(),
            $"Received advance deposit of {request.Amount:N2} via {request.PaymentMethod}",
            AuditActionStatus.Success, hospitalId: request.HospitalId, branchId: request.BranchId, cancellationToken: cancellationToken);

        return (await GetPatientDepositsAsync(request.HospitalId, request.PatientId, cancellationToken)).First(d => d.Id == depositId);
    }

    public async Task<InvoiceDto> RecordPaymentAsync(Guid invoiceId, RecordPaymentRequest request, CancellationToken cancellationToken = default)
    {
        var preview = await _dbContext.Invoices.AsNoTracking().FirstOrDefaultAsync(i => i.Id == invoiceId, cancellationToken)
            ?? throw new NotFoundException("Invoice", invoiceId);

        await _tenantScope.EnsureHospitalAccessAsync(preview.HospitalId, "RecordPayment", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(preview.HospitalId, preview.BranchId, "RecordPayment", cancellationToken);

        var now = _dateTime.UtcNow;
        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
        var amt = Math.Round(request.Amount, 2);

        await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var invoice = await _dbContext.Invoices
                .Include(i => i.Hospital)
                .FirstOrDefaultAsync(i => i.Id == invoiceId, ct)
                ?? throw new NotFoundException("Invoice", invoiceId);

            if (invoice.Status is InvoiceStatus.Draft or InvoiceStatus.Cancelled or InvoiceStatus.Refunded)
                throw new ConflictException($"Payments can only be recorded on Approved or PartiallyPaid invoices (current: {invoice.Status}).", "INVOICE_NOT_PAYABLE");

            if (amt > invoice.BalanceDue)
                throw new ConflictException($"Payment amount ({amt:N2}) exceeds remaining balance due ({invoice.BalanceDue:N2}).", "OVERPAYMENT_NOT_ALLOWED");

            var txType = PaymentTransactionType.Payment;
            string debitAccount = request.PaymentMethod == PaymentMethod.Cash ? "1000" : "1010";

            if (request.PaymentMethod == PaymentMethod.AdvanceDeposit)
            {
                if (!request.PatientDepositId.HasValue)
                    throw new ValidationAppException(["PatientDepositId is required when paying via AdvanceDeposit."]);

                var deposit = await _dbContext.PatientDeposits
                    .FirstOrDefaultAsync(d => d.Id == request.PatientDepositId.Value && d.HospitalId == invoice.HospitalId && d.PatientId == invoice.PatientId, ct)
                    ?? throw new ValidationAppException(["Patient advance deposit not found for this patient."]);

                if (amt > deposit.RemainingBalance)
                    throw new ConflictException($"Deposit '{deposit.DepositNumber}' only has {deposit.RemainingBalance:N2} remaining.", "INSUFFICIENT_DEPOSIT_BALANCE");

                deposit.RemainingBalance -= amt;
                txType = PaymentTransactionType.DepositApplication;
                debitAccount = "2100";
            }

            var dateScope = now.ToString("yyyyMMdd");
            var recNo = await _sequenceService.NextFormattedNumberAsync(
                invoice.HospitalId, "BILL_RECEIPT_NO", $"{invoice.Hospital.Code}-RCP-{dateScope}", dateScope, padWidth: 5, ct);

            _dbContext.PaymentTransactions.Add(new PaymentTransaction
            {
                HospitalId = invoice.HospitalId,
                BranchId = invoice.BranchId,
                InvoiceId = invoice.Id,
                PatientId = invoice.PatientId,
                PatientDepositId = request.PatientDepositId,
                ReceiptNumber = recNo,
                TransactionType = txType,
                PaymentMethod = request.PaymentMethod,
                Amount = amt,
                TransactionDateUtc = now,
                ReferenceNumber = request.ReferenceNumber?.Trim(),
                Notes = request.Notes?.Trim(),
                ProcessedBy = actor
            });

            invoice.PaidAmount += amt;
            invoice.BalanceDue = Math.Max(0m, invoice.TotalAmount - invoice.PaidAmount);
            invoice.Status = invoice.BalanceDue == 0m ? InvoiceStatus.Paid : InvoiceStatus.PartiallyPaid;

            await AccountingLedgerHelper.PostBalancedEntryAsync(
                _dbContext, _sequenceService,
                invoice.HospitalId, invoice.BranchId,
                "PaymentReceipt", invoice.Id, recNo,
                $"Payment {recNo} applied to {invoice.InvoiceNumber} ({request.PaymentMethod})",
                [
                    (debitAccount, amt, 0m, $"{request.PaymentMethod} - {recNo}"),
                    ("1100", 0m, amt, $"Clear AR - {invoice.InvoiceNumber}")
                ],
                now, actor, ct);

            await _dbContext.SaveChangesAsync(ct);
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "BILLING", "PAYMENT_RECORDED", "Invoice", preview.Id.ToString(),
            $"Recorded payment {amt:N2} via {request.PaymentMethod} on {preview.InvoiceNumber}",
            AuditActionStatus.Success, hospitalId: preview.HospitalId, branchId: preview.BranchId, cancellationToken: cancellationToken);

        return await GetInvoiceByIdAsync(invoiceId, cancellationToken);
    }

    public async Task<PaymentTransactionDto> ProcessRefundAsync(
        Guid invoiceId,
        CreateRefundRequest request,
        CancellationToken cancellationToken = default)
    {
        var preview = await _dbContext.Invoices.AsNoTracking().FirstOrDefaultAsync(i => i.Id == invoiceId, cancellationToken)
            ?? throw new NotFoundException("Invoice", invoiceId);

        await _tenantScope.EnsureHospitalAccessAsync(preview.HospitalId, "ProcessRefund", cancellationToken);
        await _tenantScope.EnsureBranchAccessAsync(preview.HospitalId, preview.BranchId, "ProcessRefund", cancellationToken);

        var now = _dateTime.UtcNow;
        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";
        var amt = Math.Round(request.Amount, 2);

        var txId = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var invoice = await _dbContext.Invoices
                .Include(i => i.Hospital)
                .FirstOrDefaultAsync(i => i.Id == invoiceId, ct)
                ?? throw new NotFoundException("Invoice", invoiceId);

            var refundable = invoice.PaidAmount - invoice.RefundedAmount;
            if (amt > refundable)
                throw new ConflictException($"Refund amount ({amt:N2}) exceeds net refundable paid amount ({refundable:N2}).", "REFUND_EXCEEDS_PAID");

            var dateScope = now.ToString("yyyyMMdd");
            var refNo = await _sequenceService.NextFormattedNumberAsync(
                invoice.HospitalId, "BILL_REFUND_NO", $"{invoice.Hospital.Code}-RFD-{dateScope}", dateScope, padWidth: 5, ct);

            var tx = new PaymentTransaction
            {
                HospitalId = invoice.HospitalId,
                BranchId = invoice.BranchId,
                InvoiceId = invoice.Id,
                PatientId = invoice.PatientId,
                ReceiptNumber = refNo,
                TransactionType = PaymentTransactionType.Refund,
                PaymentMethod = request.PaymentMethod,
                Amount = amt,
                TransactionDateUtc = now,
                ReferenceNumber = request.ReferenceNumber?.Trim(),
                Notes = request.Reason.Trim(),
                ProcessedBy = actor,
                ApprovedBy = actor
            };
            _dbContext.PaymentTransactions.Add(tx);

            invoice.RefundedAmount += amt;
            if (invoice.RefundedAmount >= invoice.PaidAmount)
                invoice.Status = InvoiceStatus.Refunded;

            var creditAccount = request.PaymentMethod == PaymentMethod.Cash ? "1000" : "1010";
            await AccountingLedgerHelper.PostBalancedEntryAsync(
                _dbContext, _sequenceService,
                invoice.HospitalId, invoice.BranchId,
                "PatientRefund", invoice.Id, refNo,
                $"Approved refund {refNo} on {invoice.InvoiceNumber}: {request.Reason.Trim()}",
                [
                    ("5000", amt, 0m, $"Refund Expense - {refNo}"),
                    (creditAccount, 0m, amt, $"Payout ({request.PaymentMethod}) - {refNo}")
                ],
                now, actor, ct);

            await _dbContext.SaveChangesAsync(ct);
            return tx.Id;
        }, cancellationToken);

        await _auditService.LogAuditAsync(
            "BILLING", "PATIENT_REFUND_APPROVED", "PaymentTransaction", txId.ToString(),
            $"Approved refund of {amt:N2} on {preview.InvoiceNumber}: {request.Reason}",
            AuditActionStatus.Success, hospitalId: preview.HospitalId, branchId: preview.BranchId, cancellationToken: cancellationToken);

        var saved = await _dbContext.PaymentTransactions.AsNoTracking().FirstAsync(t => t.Id == txId, cancellationToken);
        return new PaymentTransactionDto
        {
            Id = saved.Id,
            HospitalId = saved.HospitalId,
            BranchId = saved.BranchId,
            InvoiceId = saved.InvoiceId,
            PatientId = saved.PatientId,
            PatientDepositId = saved.PatientDepositId,
            ReceiptNumber = saved.ReceiptNumber,
            TransactionType = saved.TransactionType,
            PaymentMethod = saved.PaymentMethod,
            Amount = saved.Amount,
            TransactionDateUtc = saved.TransactionDateUtc,
            ReferenceNumber = saved.ReferenceNumber,
            Notes = saved.Notes,
            ProcessedBy = saved.ProcessedBy,
            ApprovedBy = saved.ApprovedBy
        };
    }

    private IQueryable<Invoice> BaseInvoiceQuery() => _dbContext.Invoices.AsNoTracking()
        .Include(i => i.Branch)
        .Include(i => i.Patient)
        .Include(i => i.Items)
        .Include(i => i.Payments);

    private static InvoiceDto MapInvoiceDto(Invoice i) => new()
    {
        Id = i.Id,
        HospitalId = i.HospitalId,
        BranchId = i.BranchId,
        BranchName = i.Branch.Name,
        InvoiceNumber = i.InvoiceNumber,
        Category = i.Category,
        PatientId = i.PatientId,
        PatientName = i.Patient.FullName,
        PatientRegistrationNumber = i.Patient.RegistrationNumber,
        OpdRegistrationId = i.OpdRegistrationId,
        AdmissionId = i.AdmissionId,
        PharmacySaleId = i.PharmacySaleId,
        LabOrderId = i.LabOrderId,
        RadiologyOrderId = i.RadiologyOrderId,
        BillingPackageId = i.BillingPackageId,
        Status = i.Status,
        InvoiceDateUtc = i.InvoiceDateUtc,
        DueDateUtc = i.DueDateUtc,
        SubTotal = i.SubTotal,
        DiscountAmount = i.DiscountAmount,
        TaxAmount = i.TaxAmount,
        TotalAmount = i.TotalAmount,
        PaidAmount = i.PaidAmount,
        RefundedAmount = i.RefundedAmount,
        BalanceDue = i.BalanceDue,
        ApprovedAtUtc = i.ApprovedAtUtc,
        ApprovedBy = i.ApprovedBy,
        DiscountApprovedBy = i.DiscountApprovedBy,
        CancellationReason = i.CancellationReason,
        Notes = i.Notes,
        Items = i.Items.Select(x => new InvoiceItemDto
        {
            Id = x.Id,
            ServiceType = x.ServiceType,
            ReferenceEntityId = x.ReferenceEntityId,
            ServiceCode = x.ServiceCode,
            Description = x.Description,
            Quantity = x.Quantity,
            UnitPrice = x.UnitPrice,
            TaxRatePercentage = x.TaxRatePercentage,
            TaxAmount = x.TaxAmount,
            DiscountAmount = x.DiscountAmount,
            LineTotal = x.LineTotal
        }).ToList(),
        Payments = i.Payments.OrderBy(p => p.TransactionDateUtc).Select(p => new PaymentTransactionDto
        {
            Id = p.Id,
            HospitalId = p.HospitalId,
            BranchId = p.BranchId,
            InvoiceId = p.InvoiceId,
            PatientId = p.PatientId,
            PatientDepositId = p.PatientDepositId,
            ReceiptNumber = p.ReceiptNumber,
            TransactionType = p.TransactionType,
            PaymentMethod = p.PaymentMethod,
            Amount = p.Amount,
            TransactionDateUtc = p.TransactionDateUtc,
            ReferenceNumber = p.ReferenceNumber,
            Notes = p.Notes,
            ProcessedBy = p.ProcessedBy,
            ApprovedBy = p.ApprovedBy
        }).ToList()
    };
}

file static class CreateInvoiceRequestExtensions
{
    public static CreateInvoiceRequest WithItems(this CreateInvoiceRequest req, List<InvoiceLineInput> items)
    {
        req.Items = items;
        return req;
    }
}

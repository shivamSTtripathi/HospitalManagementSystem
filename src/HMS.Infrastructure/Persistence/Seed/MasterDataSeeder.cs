using HMS.Domain.Entities.MasterData;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HMS.Infrastructure.Persistence.Seed;

/// <summary>
/// Idempotently seeds legitimate system reference categories and lookup values without creating fake operational data.
/// </summary>
public static class MasterDataSeeder
{
    public static async Task SeedAsync(HmsDbContext dbContext, ILogger logger, CancellationToken cancellationToken = default)
    {
        var categorySpecs = new (string Code, string Name, string Description, string[] Values)[]
        {
            ("HOSPITAL_TYPE", "Hospital Types", "Classification of hospital facilities",
                ["General Hospital", "Multi-Specialty Hospital", "Super-Specialty Hospital", "Specialty Clinic", "Diagnostic Center", "Teaching Hospital"]),
            ("DEPARTMENT_CATEGORY", "Department Categories", "Functional grouping for hospital departments",
                ["Clinical", "Diagnostic", "Pharmacy", "Emergency & Critical Care", "Surgical", "Administrative", "Support"]),
            ("DOCTOR_SPECIALIZATION", "Doctor Specializations", "Medical specialties",
                ["General Medicine", "Cardiology", "Neurology", "Orthopedics", "Pediatrics", "Gynecology & Obstetrics", "Dermatology", "ENT", "Ophthalmology", "General Surgery", "Radiology", "Anesthesiology", "Emergency Medicine", "Pathology", "Psychiatry"]),
            ("STAFF_CATEGORY", "Staff Categories", "Hospital staff classification",
                ["Nurse", "Receptionist", "Pharmacist", "Laboratory Technician", "Radiologist", "Radiology Technician", "Accountant", "Billing Executive", "HR Personnel", "Administrative", "Support"]),
            ("DESIGNATION", "Designations", "Standard hospital designations",
                ["Medical Superintendent", "Senior Consultant", "Consultant", "Resident Doctor", "Nursing Superintendent", "Staff Nurse", "Senior Receptionist", "Chief Pharmacist", "Laboratory Manager", "Radiographer", "Accounts Officer", "HR Manager", "Operations Manager"]),
            ("BLOOD_GROUP", "Blood Groups", "ABO and Rh blood groups",
                ["A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"]),
            ("GENDER", "Gender Options", "Patient and staff gender options",
                ["Male", "Female", "Other", "Prefer Not to Say"]),
            ("PATIENT_TYPE", "Patient Types", "Registration billing/category classification",
                ["General", "Emergency", "Corporate", "Insurance", "Government Scheme", "Staff Dependent"]),
            ("APPOINTMENT_TYPE", "Appointment Types", "OPD appointment classification",
                ["New Consultation", "Follow-Up", "Walk-In", "Emergency", "Health Checkup", "Teleconsultation"]),
            ("CONSULTATION_TYPE", "Consultation Types", "Clinical consultation encounter type",
                ["In-Person OPD", "Follow-Up Review", "Specialist Referral", "Pre-Surgical Evaluation"]),
            ("WARD_CATEGORY", "Ward Categories", "Inpatient ward classifications",
                ["General Ward", "Semi-Private Ward", "Private Suite", "ICU", "NICU", "Isolation Ward", "Emergency Bay"]),
            ("BED_CATEGORY", "Bed Categories", "Hospital bed tier classification",
                ["General Bed", "Semi-Private Bed", "Private Bed", "ICU Bed", "Isolation Bed", "Emergency Trolley"]),
            ("MEDICATION_ROUTE", "Medication Routes", "Routes of administration for e-Prescriptions and MAR",
                ["Oral", "IV", "IM", "Subcutaneous", "Topical", "Inhalation", "Sublingual", "Ophthalmic"]),
            ("LAB_CATEGORY", "Laboratory Categories", "Laboratory department test classifications",
                ["Hematology", "Biochemistry", "Microbiology", "Serology", "Immunology", "Clinical Pathology", "Molecular Diagnostics"]),
            ("SAMPLE_TYPE", "Specimen Types", "Laboratory biological sample classifications",
                ["Whole Blood", "Serum", "Plasma", "Urine", "Stool", "Sputum", "Swab", "CSF", "Tissue Biopsy"]),
            ("RADIOLOGY_MODALITY", "Radiology Modalities", "Diagnostic imaging equipment modalities",
                ["X-Ray", "CT", "MRI", "Ultrasound", "ECG", "Echocardiography", "Mammography", "Fluoroscopy"]),
            ("MEDICINE_CATEGORY", "Medicine Categories", "Therapeutic medicine classifications for Pharmacy",
                ["Antibiotic", "Analgesic", "Antipyretic", "Antihypertensive", "Antidiabetic", "Cardiovascular", "Gastrointestinal", "Respiratory", "IV Fluids", "Emergency Care"]),
            ("INVENTORY_CATEGORY", "Inventory Categories", "Hospital stores and consumable classifications",
                ["Surgical Consumables", "Medical Disposables", "Diagnostic Reagents", "Personal Protective Equipment", "Linen & Housekeeping", "Biomedical Spare Parts", "General Stationery"]),
            ("PAYMENT_METHOD", "Payment Tender Methods", "Accepted hospital billing and deposit tender channels",
                ["Cash", "Card", "UPI", "Bank Transfer", "Cheque", "Insurance", "Advance Deposit"]),
            ("INSURANCE_PROVIDER_TYPE", "Insurance & Payer Types", "Payer and TPA classifications for hospital claims",
                ["Insurance Carrier", "Third-Party Administrator (TPA)", "Corporate Sponsor", "Government Health Scheme"]),
            ("BLOOD_COMPONENT", "Blood Bank Components", "Processed blood component fractions",
                ["Whole Blood", "Packed Red Blood Cells (PRBC)", "Fresh Frozen Plasma (FFP)", "Platelet Concentrate", "Cryoprecipitate"]),
            ("AMBULANCE_TYPE", "Ambulance Vehicle Classifications", "Emergency transport fleet classifications",
                ["Basic Life Support (BLS)", "Advanced Life Support (ALS)", "Neonatal Transport", "Patient Transfer Van"])
        };

        var existingCategories = await dbContext.MasterDataCategories
            .IgnoreQueryFilters()
            .ToDictionaryAsync(c => c.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);

        foreach (var (code, name, desc, _) in categorySpecs)
        {
            if (!existingCategories.ContainsKey(code))
            {
                var cat = new MasterDataCategory
                {
                    Code = code,
                    Name = name,
                    Description = desc,
                    IsSystemCategory = true,
                    IsActive = true
                };
                dbContext.MasterDataCategories.Add(cat);
                existingCategories[code] = cat;
            }
        }
        await dbContext.SaveChangesAsync(cancellationToken);

        var existingValues = await dbContext.MasterDataValues
            .IgnoreQueryFilters()
            .Where(v => v.HospitalId == null)
            .Select(v => new { v.CategoryId, v.Code })
            .ToListAsync(cancellationToken);

        var valueSet = existingValues.Select(v => (v.CategoryId, v.Code)).ToHashSet();
        var added = 0;

        foreach (var (code, _, _, values) in categorySpecs)
        {
            var cat = existingCategories[code];
            for (var i = 0; i < values.Length; i++)
            {
                var valName = values[i];
                var valCode = valName.ToUpperInvariant()
                    .Replace(" ", "_")
                    .Replace("&", "AND")
                    .Replace("+", "_POS")
                    .Replace("-", "_NEG")
                    .Replace("/", "_");

                if (valueSet.Add((cat.Id, valCode)))
                {
                    dbContext.MasterDataValues.Add(new MasterDataValue
                    {
                        CategoryId = cat.Id,
                        HospitalId = null,
                        Code = valCode,
                        Name = valName,
                        DisplayOrder = i + 1,
                        IsSystemValue = true,
                        IsActive = true
                    });
                    added++;
                }
            }
        }

        if (added > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Seeded {Count} reference master data values.", added);
        }
    }
}

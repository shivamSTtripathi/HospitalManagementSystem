using System.Numerics;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;

namespace HMS.Infrastructure.Services.Diagnostics;

/// <summary>
/// Configurable local DICOM/PACS adapter producing valid 2.25-root StudyInstanceUIDs and PACS viewer references
/// until bridged to an external Orthanc / DCM4CHEE DICOMweb endpoint.
/// </summary>
public sealed class DefaultPacsDicomAdapter : IPacsDicomAdapter
{
    public Task<PacsStudyRegistrationResult> RegisterStudyAcquisitionAsync(
        string accessionNumber,
        string modality,
        string? externalStudyInstanceUid,
        CancellationToken cancellationToken = default)
    {
        var studyUid = string.IsNullOrWhiteSpace(externalStudyInstanceUid)
            ? BuildDicomUuidOid()
            : externalStudyInstanceUid.Trim();

        var url = $"/pacs/studies/{Uri.EscapeDataString(studyUid)}?accession={Uri.EscapeDataString(accessionNumber)}&modality={Uri.EscapeDataString(modality)}";

        return Task.FromResult(new PacsStudyRegistrationResult
        {
            StudyInstanceUid = studyUid,
            PacsStudyUrl = url
        });
    }

    private static string BuildDicomUuidOid()
    {
        var bytes = Guid.CreateVersion7().ToByteArray();
        Array.Resize(ref bytes, 17);
        var positive = new BigInteger(bytes, isUnsigned: true);
        return $"2.25.{positive}";
    }
}

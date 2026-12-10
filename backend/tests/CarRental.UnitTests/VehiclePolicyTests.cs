using CarRental.Api.Modules.Vehicle.Application;
using CarRental.Api.Modules.Vehicle.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.UnitTests;

public sealed class VehiclePolicyTests
{
    private static VehicleUpsertRequest Valid => new("51A-123.45","Toyota","Vios",2024,VehicleType.Sedan,TransmissionType.Automatic,FuelType.Gasoline,5,100000,700000,"79","Quận 7","Địa chỉ thử nghiệm","Xe thử nghiệm",true,null);
    [Theory]
    [InlineData("51a-123.45","51A12345")]
    [InlineData(" 51 A 12345 ","51A12345")]
    [InlineData("51A12345","51A12345")]
    public void PlateNormalization(string input,string expected)=>Assert.Equal(expected,VehiclePolicy.NormalizePlate(input));
    [Theory]
    [InlineData("")][InlineData("@1234")][InlineData("51/1234")][InlineData("A")]
    public void InvalidPlateRejected(string input)=>Assert.Throws<VehicleException>(()=>VehiclePolicy.NormalizePlate(input));
    [Fact] public void IndependentRatesAllowed()=>VehiclePolicy.Validate(Valid,2026);
    [Theory]
    [InlineData(0,100000,5,2024)][InlineData(100000,-1,5,2024)][InlineData(100000,100000,1,2024)][InlineData(100000,100000,10,2024)][InlineData(100000,100000,5,1949)][InlineData(100000,100000,5,2028)]
    public void InvalidVehicleRejected(long hourly,long daily,int seats,int year)=>Assert.Throws<VehicleException>(()=>VehiclePolicy.Validate(Valid with {HourlyRate=hourly,DailyRate=daily,SeatingCapacity=seats,ManufactureYear=year},2026));
    [Theory]
    [InlineData(ApprovalStatus.Approved,ListingStatus.Active,false,true)]
    [InlineData(ApprovalStatus.Approved,ListingStatus.Hidden,false,false)]
    [InlineData(ApprovalStatus.Approved,ListingStatus.Hidden,true,true)]
    [InlineData(ApprovalStatus.Approved,ListingStatus.Suspended,true,false)]
    [InlineData(ApprovalStatus.Approved,ListingStatus.Deleted,true,false)]
    [InlineData(ApprovalStatus.Draft,ListingStatus.Hidden,true,false)]
    [InlineData(ApprovalStatus.Pending,ListingStatus.Active,false,false)]
    public void ListingEligibility(ApprovalStatus approval,ListingStatus listing,bool existing,bool expected)=>Assert.Equal(expected,VehiclePolicy.ListingEligible(new VehicleListing{ApprovalStatus=approval,ListingStatus=listing},existing));
    private static DateTimeOffset Until => new(2026,12,10,16,59,59,TimeSpan.Zero);
    private static VehicleDocument[] Documents()=>[new(){DocumentType=VehicleDocumentType.Registration,DocumentStatus=DocumentStatus.Approved},new(){DocumentType=VehicleDocumentType.Inspection,DocumentStatus=DocumentStatus.Approved,ExpiresOn=new(2026,12,10)},new(){DocumentType=VehicleDocumentType.CompulsoryInsurance,DocumentStatus=DocumentStatus.Approved,ExpiresOn=new(2026,12,10)}];
    [Fact] public void ValidThroughVietnamLocalExpiryDate()=>Assert.True(VehiclePolicy.DocumentsValid(true,Documents(),Until));
    [Fact] public void NextVietnamDateNotCovered()=>Assert.False(VehiclePolicy.DocumentsValid(true,Documents(),Until.AddSeconds(1)));
    [Fact] public void InspectionRequired()=>Assert.False(VehiclePolicy.DocumentsValid(true,Documents().Where(x=>x.DocumentType!=VehicleDocumentType.Inspection),Until));
    [Fact] public void InspectionExemptMayOmitInspection()=>Assert.True(VehiclePolicy.DocumentsValid(false,Documents().Where(x=>x.DocumentType!=VehicleDocumentType.Inspection),Until));
    [Fact] public void PendingIsNotApproved(){var docs=Documents();docs[0].DocumentStatus=DocumentStatus.Pending;Assert.False(VehiclePolicy.DocumentsValid(true,docs,Until));Assert.True(VehiclePolicy.DocumentsValid(true,docs,Until,false));}
    [Fact] public void SupersededIsNotCurrent(){var docs=Documents();docs[1].IsCurrent=false;Assert.False(VehiclePolicy.DocumentsValid(true,docs,Until));}
    [Fact] public void InsuranceMustHaveExpiry(){var docs=Documents();docs[2].ExpiresOn=null;Assert.False(VehiclePolicy.DocumentsValid(true,docs,Until));}
    [Fact] public void CompleteSubmissionHasNoIssues()=>Assert.Empty(VehiclePolicy.ReviewIssues(3,1,true,Documents(),Until,false));
    [Theory]
    [InlineData(0,0)][InlineData(2,0)][InlineData(11,2)]
    public void ImageIssues(int count,int primary)
    {
        var issues=VehiclePolicy.ReviewIssues(count,primary,true,Documents(),Until,false);
        Assert.Contains("IMAGE_COUNT",issues);Assert.Contains("PRIMARY_IMAGE",issues);
    }
    [Fact] public void MissingInspectionReportedButExemptIsAllowed()
    {
        var docs=Documents().Where(d=>d.DocumentType!=VehicleDocumentType.Inspection).ToArray();
        Assert.Contains("INSPECTION_MISSING",VehiclePolicy.ReviewIssues(3,1,true,docs,Until,false));
        Assert.Empty(VehiclePolicy.ReviewIssues(3,1,false,docs,Until,false));
    }
    [Fact] public void RejectedAndExpiredDocumentsReportedSeparately()
    {
        var docs=Documents();docs[0].DocumentStatus=DocumentStatus.Rejected;docs[2].ExpiresOn=new(2026,12,9);
        var issues=VehiclePolicy.ReviewIssues(3,1,true,docs,Until,false);
        Assert.Contains("REGISTRATION_STATUS",issues);Assert.Contains("COMPULSORY_INSURANCE_EXPIRY",issues);
    }
    [Fact] public void PendingAllowedAtSubmissionButNotApproval()
    {
        var docs=Documents();docs[1].DocumentStatus=DocumentStatus.Pending;
        Assert.Empty(VehiclePolicy.ReviewIssues(3,1,true,docs,Until,false));
        Assert.Contains("INSPECTION_STATUS",VehiclePolicy.ReviewIssues(3,1,true,docs,Until,true));
    }
    [Fact] public void SupersededInspectionCannotSatisfyChecklist()
    {
        var docs=Documents();docs[1].IsCurrent=false;
        Assert.Contains("INSPECTION_MISSING",VehiclePolicy.ReviewIssues(3,1,true,docs,Until,false));
    }
    [Fact] public void ExpiredStatusHasExpiryIssue()
    {
        var docs=Documents();docs[1].DocumentStatus=DocumentStatus.Expired;
        Assert.Contains("INSPECTION_EXPIRY",VehiclePolicy.ReviewIssues(3,1,true,docs,Until,false));
    }
    [Fact] public void ChangedVersionRejected()=>Assert.Throws<VehicleException>(()=>VehiclePolicy.RequireVersion([1,2],Convert.ToBase64String([3,4])));
    [Fact] public void MatchingVersionAccepted()=>VehiclePolicy.RequireVersion([1,2],Convert.ToBase64String([1,2]));
    [Theory]
    [InlineData(31,null)][InlineData(30,30)][InlineData(8,30)][InlineData(7,7)][InlineData(0,7)][InlineData(-1,null)]
    public void ReminderThreshold(int remaining,int? expected){var now=new DateOnly(2026,12,1);Assert.Equal(expected,VehicleDocumentWorker.ReminderDays(now.AddDays(remaining),now));}
    [Fact] public void PdfNotPublicImage()=>Assert.Null(VehicleFileService.DetectContentType("%PDF-1.7"u8.ToArray(),true));
    [Fact] public void PdfAllowedForDocuments()=>Assert.Equal("application/pdf",VehicleFileService.DetectContentType("%PDF-1.7"u8.ToArray(),false));
    [Fact] public void SvgRejected()=>Assert.Null(VehicleFileService.DetectContentType("<svg/>"u8.ToArray(),false));
    [Fact] public void PngSignatureDetected()=>Assert.Equal("image/png",VehicleFileService.DetectContentType([137,80,78,71,13,10,26,10],true));
}

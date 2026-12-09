using System.Security.Claims;
using CarRental.Api.Modules.Vehicle.Application;
using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Vehicle.Api;

public sealed record VehicleActionRequest(string? Reason,bool PublishOnApproval = true);
[ApiController]
public sealed class VehicleController(VehicleManagementService management,VehiclePublicService publicService,VehicleFileService files) : ControllerBase
{
    private Guid Actor=>Guid.TryParse(User.FindFirstValue(AuthClaimNames.AccountId),out var id)?id:Guid.Empty;
    private bool Admin=>User.IsInRole(RoleNames.Admin);
    private async Task<IActionResult> Execute<T>(Func<Task<T>> action,int status=200,bool authenticated=true)
    {
        IActionResult Error(int s,string code)=>StatusCode(s,new ApiResponse<object>(false,"Không thể thực hiện yêu cầu phương tiện.",null,[new ApiError(code,null,code)],HttpContext.TraceIdentifier));
        if(authenticated&&Actor==Guid.Empty)return Error(401,"UNAUTHENTICATED");
        try{return StatusCode(status,new ApiResponse<T>(true,"Thành công.",await action(),[],HttpContext.TraceIdentifier));}
        catch(VehicleException e){return Error(e.Status,e.Code);}
        catch(BookingRequestException e){return Error(e.Status,e.Code);}
        catch(DbUpdateConcurrencyException){return Error(409,"VERSION_CONFLICT");}
        catch(DbUpdateException){return Error(409,"DATABASE_CONFLICT");}
        catch(TimeoutException){return Error(409,"REQUEST_IN_PROGRESS");}
    }
    [AllowAnonymous,HttpGet("api/v1/vehicles")]
    public Task<IActionResult> Search([FromQuery] VehicleSearch query,CancellationToken ct)=>Execute(()=>publicService.Search(query,ct),authenticated:false);
    [AllowAnonymous,HttpGet("api/v1/vehicles/{vehicleId:guid}")]
    public Task<IActionResult> PublicDetail(Guid vehicleId,CancellationToken ct)=>Execute(()=>publicService.Detail(vehicleId,ct),authenticated:false);
    [AllowAnonymous,HttpGet("api/v1/vehicles/{vehicleId:guid}/availability")]
    public Task<IActionResult> Availability(Guid vehicleId,DateTimeOffset scheduledStartAt,DateTimeOffset scheduledEndAt,CancellationToken ct)=>Execute(()=>publicService.Availability(vehicleId,scheduledStartAt,scheduledEndAt,ct),authenticated:false);
    [AllowAnonymous,HttpGet("api/v1/vehicles/{vehicleId:guid}/reviews")]
    public Task<IActionResult> Reviews(Guid vehicleId,CancellationToken ct,int page=1,int pageSize=20)=>Execute(()=>publicService.Reviews(vehicleId,page,pageSize,ct),authenticated:false);
    [Authorize(Roles=RoleNames.VehicleOwner),HttpGet("api/v1/owner/vehicles")]
    public Task<IActionResult> OwnerList(string? q,ApprovalStatus? approvalStatus,ListingStatus? listingStatus,CancellationToken ct,int page=1,int pageSize=20)=>Execute(()=>management.List(Actor,false,q,null,approvalStatus,listingStatus,page,pageSize,ct));
    [Authorize(Roles=RoleNames.Admin),HttpGet("api/v1/admin/vehicles")]
    public Task<IActionResult> AdminList(string? q,Guid? ownerId,ApprovalStatus? approvalStatus,ListingStatus? listingStatus,CancellationToken ct,int page=1,int pageSize=20)=>Execute(()=>management.List(Actor,true,q,ownerId,approvalStatus,listingStatus,page,pageSize,ct));
    [Authorize(Roles=RoleNames.VehicleOwner),HttpGet("api/v1/owner/vehicles/{vehicleId:guid}")]
    public Task<IActionResult> OwnerDetail(Guid vehicleId,CancellationToken ct)=>Execute(()=>management.Detail(vehicleId,Actor,false,ct));
    [Authorize(Roles=RoleNames.Admin),HttpGet("api/v1/admin/vehicles/{vehicleId:guid}")]
    public Task<IActionResult> AdminDetail(Guid vehicleId,CancellationToken ct)=>Execute(()=>management.Detail(vehicleId,Actor,true,ct));
    [Authorize(Roles=RoleNames.VehicleOwner),HttpPost("api/v1/owner/vehicles")]
    public Task<IActionResult> Create(VehicleUpsertRequest request,CancellationToken ct)=>Execute(()=>management.Create(Actor,request,ct),201);
    [Authorize(Roles=RoleNames.VehicleOwner),HttpPatch("api/v1/owner/vehicles/{vehicleId:guid}")]
    public Task<IActionResult> Update(Guid vehicleId,VehicleUpsertRequest request,CancellationToken ct)=>Execute(()=>management.Update(vehicleId,Actor,request,ct));
    [Authorize(Roles=RoleNames.VehicleOwner),HttpPost("api/v1/owner/vehicles/{vehicleId:guid}/submit-review")]
    public Task<IActionResult> Submit(Guid vehicleId,VehicleActionRequest r,CancellationToken ct)=>Execute(()=>management.Change(vehicleId,Actor,false,"submit-review",null,r.PublishOnApproval,ct));
    [Authorize(Roles=RoleNames.VehicleOwner),HttpPost("api/v1/owner/vehicles/{vehicleId:guid}/hide")]
    public Task<IActionResult> Hide(Guid vehicleId,CancellationToken ct)=>Execute(()=>management.Change(vehicleId,Actor,false,"hide",null,false,ct));
    [Authorize(Roles=RoleNames.VehicleOwner),HttpPost("api/v1/owner/vehicles/{vehicleId:guid}/restore")]
    public Task<IActionResult> Restore(Guid vehicleId,CancellationToken ct)=>Execute(()=>management.Change(vehicleId,Actor,false,"restore",null,false,ct));
    [Authorize(Roles=RoleNames.VehicleOwner),HttpDelete("api/v1/owner/vehicles/{vehicleId:guid}")]
    public Task<IActionResult> Delete(Guid vehicleId,CancellationToken ct)=>Execute(()=>management.Change(vehicleId,Actor,false,"delete",null,false,ct));
    [Authorize(Roles=RoleNames.Admin),HttpPost("api/v1/admin/vehicles/{vehicleId:guid}/review")]
    public Task<IActionResult> Review(Guid vehicleId,VehicleReviewRequest request,CancellationToken ct)=>Execute(()=>management.Review(vehicleId,Actor,request,ct));
    [Authorize(Roles=RoleNames.Admin),HttpPost("api/v1/admin/vehicles/{vehicleId:guid}/suspend")]
    public Task<IActionResult> Suspend(Guid vehicleId,VehicleActionRequest r,CancellationToken ct)=>Execute(()=>management.Change(vehicleId,Actor,true,"suspend",r.Reason,false,ct));
    [Authorize(Roles=RoleNames.Admin),HttpPost("api/v1/admin/vehicles/{vehicleId:guid}/reinstate")]
    public Task<IActionResult> Reinstate(Guid vehicleId,VehicleActionRequest r,CancellationToken ct)=>Execute(()=>management.Change(vehicleId,Actor,true,"reinstate",r.Reason,false,ct));
    [Authorize(Roles=RoleNames.VehicleOwner),HttpGet("api/v1/owner/vehicles/{vehicleId:guid}/unavailable-periods")]
    public Task<IActionResult> Periods(Guid vehicleId,DateTimeOffset? from,DateTimeOffset? to,CancellationToken ct)=>Execute(()=>management.Periods(vehicleId,Actor,from,to,ct));
    [Authorize(Roles=RoleNames.VehicleOwner),HttpPost("api/v1/owner/vehicles/{vehicleId:guid}/unavailable-periods")]
    public Task<IActionResult> AddPeriod(Guid vehicleId,VehiclePeriodRequest r,CancellationToken ct)=>Execute(()=>management.SavePeriod(vehicleId,Actor,null,r,ct),201);
    [Authorize(Roles=RoleNames.VehicleOwner),HttpPatch("api/v1/owner/vehicles/{vehicleId:guid}/unavailable-periods/{periodId:guid}")]
    public Task<IActionResult> EditPeriod(Guid vehicleId,Guid periodId,VehiclePeriodRequest r,CancellationToken ct)=>Execute(()=>management.SavePeriod(vehicleId,Actor,periodId,r,ct));
    [Authorize(Roles=RoleNames.VehicleOwner),HttpDelete("api/v1/owner/vehicles/{vehicleId:guid}/unavailable-periods/{periodId:guid}")]
    public Task<IActionResult> DeletePeriod(Guid vehicleId,Guid periodId,CancellationToken ct)=>Execute(()=>management.DeletePeriod(vehicleId,Actor,periodId,ct));
    [Authorize(Roles=RoleNames.VehicleOwner),HttpPost("api/v1/owner/vehicles/{vehicleId:guid}/images"),RequestSizeLimit(6*1024*1024)]
    public Task<IActionResult> UploadImage(Guid vehicleId,IFormFile file,[FromForm]bool isPrimary,CancellationToken ct)=>Execute(()=>files.UploadImage(vehicleId,Actor,file,isPrimary,ct),201);
    [Authorize(Roles=RoleNames.VehicleOwner),HttpPatch("api/v1/owner/vehicles/{vehicleId:guid}/images/{imageId:guid}")]
    public Task<IActionResult> EditImage(Guid vehicleId,Guid imageId,VehicleImageUpdate r,CancellationToken ct)=>Execute(()=>files.UpdateImage(vehicleId,Actor,imageId,r,ct));
    [Authorize(Roles=RoleNames.VehicleOwner),HttpDelete("api/v1/owner/vehicles/{vehicleId:guid}/images/{imageId:guid}")]
    public Task<IActionResult> DeleteImage(Guid vehicleId,Guid imageId,CancellationToken ct)=>Execute(()=>files.DeleteImage(vehicleId,Actor,imageId,ct));
    [Authorize(Roles=RoleNames.VehicleOwner),HttpPost("api/v1/owner/vehicles/{vehicleId:guid}/documents"),RequestSizeLimit(11*1024*1024)]
    public Task<IActionResult> UploadDocument(Guid vehicleId,IFormFile file,[FromForm]string documentType,[FromForm]DateOnly? expiresOn,CancellationToken ct)=>Execute(()=>files.UploadDocument(vehicleId,Actor,file,ParseDocumentType(documentType),expiresOn,ct),201);
    private static VehicleDocumentType ParseDocumentType(string value)
    {try{return WireEnum<VehicleDocumentType>.Parse(value);}catch(ArgumentException){throw new VehicleException("INVALID_DOCUMENT_TYPE",400);}}
    private async Task<IActionResult> Download(Func<Task<VehicleFileDownload>> action)
    {
        try{var f=await action();Response.Headers["X-Content-Type-Options"]="nosniff";Response.Headers["Cache-Control"]="private, no-store";return File(f.Content,f.ContentType,f.DownloadName);}
        catch(VehicleException e){return StatusCode(e.Status);}
        catch(BookingRequestException e){return StatusCode(e.Status);}
    }
    [Authorize(Roles=RoleNames.VehicleOwner+","+RoleNames.Admin),HttpGet("api/v1/owner/vehicles/{vehicleId:guid}/documents/{documentId:guid}/file")]
    public Task<IActionResult> DocumentFile(Guid vehicleId,Guid documentId,CancellationToken ct)=>Download(()=>files.PrivateFile(vehicleId,documentId,Actor,Admin,false,ct));
    [Authorize(Roles=RoleNames.VehicleOwner+","+RoleNames.Admin),HttpGet("api/v1/owner/vehicles/{vehicleId:guid}/images/{imageId:guid}/file")]
    public Task<IActionResult> ImageFile(Guid vehicleId,Guid imageId,CancellationToken ct)=>Download(()=>files.PrivateFile(vehicleId,imageId,Actor,Admin,true,ct));
    [AllowAnonymous,HttpGet("api/v1/files/public/{fileId:guid}")]
    public Task<IActionResult> PublicImage(Guid fileId,CancellationToken ct)=>Download(()=>files.PublicFile(fileId,ct));
}

using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;
using HRM.Application.Helpers;

/// <summary>
/// Nhiệm vụ: Tiếp nhận và điều hướng các yêu cầu HTTP API cho phân hệ TaiLenTepController.
/// </summary>
namespace HRM.Api.Controllers
{
    [Route("api/file")]
    [ApiController]
    [Authorize]
    public class FileUploadController : ControllerBase
    {
        private readonly IWebHostEnvironment _webHostEnvironment;
        private const string UPLOAD_FOLDER = "uploads";
        private const string EMPLOYEE_CARD_FOLDER = "employee-cards";
        private const string EMPLOYEE_AVATAR_FOLDER = "employee-avatars";

        public FileUploadController(IWebHostEnvironment webHostEnvironment)
        {
            _webHostEnvironment = webHostEnvironment;
        }

        /// <summary>
        /// Upload ảnh thẻ nhân viên
        /// </summary>
        [HttpPost("upload-anh-the")]
        public async Task<IActionResult> UploadAnhThe(IFormFile file)
        {
            if (file == null)
            {
                return BadRequest("Vui lòng chọn tệp để upload.");
            }

            // Mở stream và chuyển xuống tầng Application để xử lý logic, đảm bảo SRP (Tránh truyền trực tiếp IFormFile)
            using var stream = file.OpenReadStream();
            
            // BƯỚC 1 & 2: Validate cơ bản (Null, dung lượng), validate định dạng (Extension) và Magic Bytes
            if (!ImageValidationHelper.IsValidImage(stream, file.FileName, file.Length, out var errorMessage))
            {
                return BadRequest(errorMessage);
            }

            try
            {
                var uploadPath = Path.Combine(_webHostEnvironment.WebRootPath ?? "wwwroot", UPLOAD_FOLDER, EMPLOYEE_CARD_FOLDER);
                if (!Directory.Exists(uploadPath))
                {
                    Directory.CreateDirectory(uploadPath);
                }

                var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
                
                // BƯỚC 3: Mã hóa tên file (Random File Naming) với Guid
                var fileName = $"{Guid.NewGuid()}{fileExtension}";
                var filePath = Path.Combine(uploadPath, fileName);

                using (var saveStream = new FileStream(filePath, FileMode.Create))
                {
                    // Copy từ stream cũ (từ IFormFile) đã đọc xong magic bytes, nó đã được tự động rewind (Position = 0) bên trong helper
                    await stream.CopyToAsync(saveStream);
                }

                var relativePath = $"/{UPLOAD_FOLDER}/{EMPLOYEE_CARD_FOLDER}/{fileName}";

                return Ok(new
                {
                    success = true,
                    message = "Upload ảnh thẻ thành công.",
                    filePath = relativePath,
                    fileName = fileName
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    success = false,
                    message = "Lỗi khi upload ảnh.",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Upload ảnh đại diện nhân viên
        /// </summary>
        [HttpPost("upload-anh-dai-dien")]
        public async Task<IActionResult> UploadAnhDaiDien(IFormFile file)
        {
            if (file == null)
            {
                return BadRequest("Vui lòng chọn tệp để upload.");
            }

            using var stream = file.OpenReadStream();

            // BƯỚC 1 & 2: Validate cơ bản (Null, dung lượng), validate định dạng (Extension) và Magic Bytes
            if (!ImageValidationHelper.IsValidImage(stream, file.FileName, file.Length, out var errorMessage))
            {
                return BadRequest(errorMessage);
            }

            try
            {
                var uploadPath = Path.Combine(_webHostEnvironment.WebRootPath ?? "wwwroot", UPLOAD_FOLDER, EMPLOYEE_AVATAR_FOLDER);
                if (!Directory.Exists(uploadPath))
                {
                    Directory.CreateDirectory(uploadPath);
                }

                var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
                
                // BƯỚC 3: Mã hóa tên file (Random File Naming) với Guid
                var fileName = $"{Guid.NewGuid()}{fileExtension}";
                var filePath = Path.Combine(uploadPath, fileName);

                using (var saveStream = new FileStream(filePath, FileMode.Create))
                {
                    await stream.CopyToAsync(saveStream);
                }

                var relativePath = $"/{UPLOAD_FOLDER}/{EMPLOYEE_AVATAR_FOLDER}/{fileName}";

                return Ok(new
                {
                    success = true,
                    message = "Upload ảnh đại diện thành công.",
                    filePath = relativePath,
                    fileName = fileName
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    success = false,
                    message = "Lỗi khi upload ảnh.",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Xóa tệp (sau khi xóa nhân viên)
        /// </summary>
        [HttpDelete("delete/{*filePath}")]
        [Authorize(Roles = "ADMIN,Admin,Quản trị viên")]
        public IActionResult DeleteFile(string filePath)
        {
            // BƯỚC 3: Chống Path Traversal (chỉ chấp nhận đường dẫn an toàn)
            if (!ImageValidationHelper.IsSafePath(filePath))
            {
                return BadRequest("Đường dẫn tệp không hợp lệ.");
            }

            try
            {
                var fullPath = Path.Combine(_webHostEnvironment.WebRootPath ?? "wwwroot", filePath.TrimStart('/'));
                
                // Kiểm tra nâng cao: Đảm bảo đường dẫn thực tế (resolved full path) không thoát ra khỏi thư mục wwwroot
                var rootPath = Path.GetFullPath(_webHostEnvironment.WebRootPath ?? "wwwroot");
                var resolvedFullPath = Path.GetFullPath(fullPath);
                
                if (!resolvedFullPath.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest("Đường dẫn tệp không hợp lệ (Path Traversal Detected).");
                }

                if (!System.IO.File.Exists(resolvedFullPath))
                {
                    return NotFound("Tệp không tồn tại.");
                }

                System.IO.File.Delete(resolvedFullPath);

                return Ok(new
                {
                    success = true,
                    message = "Xóa tệp thành công.",
                    filePath = filePath
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    success = false,
                    message = "Lỗi khi xóa tệp.",
                    error = ex.Message
                });
            }
        }
    }
}


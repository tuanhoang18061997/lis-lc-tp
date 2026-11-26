using Management.BL;
using Management.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using SelectPdf;
using System;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using IHostingEnvironment = Microsoft.AspNetCore.Hosting.IHostingEnvironment;

namespace Management.Controllers
{
    public class XQ_ProcessController : Controller
    {
        private readonly ILogger<XQ_ProcessController> _logger;
        private readonly PatientCDHABL _patientCDHABL;
        private readonly ObjectBL _objectBL;
        private readonly LocationBL _locationBL;
        private readonly DoctorBL _doctorBL;
        private readonly UserBL _userBL;
        private readonly CategoryBL _categoryBL;
        private readonly ServiceBL _serviceBL;
        public readonly ResultCDHABL _resultCDHABL;
        private readonly SettingBL _settingBL;
        private readonly GroupBL _groupBL;
        private readonly ToolBL _toolBL;
        private readonly HospitalBL _hospitalBL;
        private readonly SampleBL _sampleBL;
        private readonly IWebHostEnvironment _environment;
        public readonly string _XQ = "XQ";
        public readonly DeviceBL _deviceBL;

        public XQ_ProcessController(ILogger<XQ_ProcessController> logger, PatientCDHABL patientCDHABL, ObjectBL objectBL, LocationBL locationBL,
                            DoctorBL doctorBL, UserBL userBL, CategoryBL categoryBL, ServiceBL serviceBL, ResultCDHABL resultCDHABL,
                            SettingBL settingBL, GroupBL groupBL, IWebHostEnvironment environment, ToolBL toolBL, HospitalBL hospitalBL, SampleBL sampleBL, DeviceBL deviceBL)
        {
            _logger = logger;
            _patientCDHABL = patientCDHABL;
            _objectBL = objectBL;
            _locationBL = locationBL;
            _doctorBL = doctorBL;
            _userBL = userBL;
            _categoryBL = categoryBL;
            _serviceBL = serviceBL;
            _resultCDHABL = resultCDHABL;
            _settingBL = settingBL;
            _groupBL = groupBL;
            _environment = environment;
            _toolBL = toolBL;
            _hospitalBL = hospitalBL;
            _sampleBL = sampleBL;
            _deviceBL = deviceBL;
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Process()
        {
            var dateTimeNow = ToolBL.Get_DateNow();
            var defaultFrom = new DateTime(dateTimeNow.Year, dateTimeNow.Month, dateTimeNow.Day, 00, 00, 00);
            var defaultTo = new DateTime(dateTimeNow.Year, dateTimeNow.Month, dateTimeNow.Day, 23, 59, 59);

            // Try to get saved dates from session/cookies first
            var savedFromStr = HttpContext.Request.Cookies[SessionKeyModel._sessionTimeSearchFrom];
            var savedToStr = HttpContext.Request.Cookies[SessionKeyModel._sessionTimeSearchTo];

            DateTime from = defaultFrom;
            DateTime to = defaultTo;

            if (!string.IsNullOrEmpty(savedFromStr) && DateTime.TryParse(savedFromStr, out var savedFrom))
            {
                // Ensure time is set to 00:00:00 for the from date
                from = new DateTime(savedFrom.Year, savedFrom.Month, savedFrom.Day, 00, 00, 00);
            }
            if (!string.IsNullOrEmpty(savedToStr) && DateTime.TryParse(savedToStr, out var savedTo))
            {
                // Ensure time is set to 23:59:59 for the to date
                to = new DateTime(savedTo.Year, savedTo.Month, savedTo.Day, 23, 59, 59);
            }

            var _userLoginId = this.GetUserLogin();
            if (_userLoginId != null)
            {
                ViewData["lstUserFunction"] = await _userBL.GetUserFunction(_userLoginId.Value);
            }

            ViewData["lstPatient"] = await _patientCDHABL.Get_ListPatient_Flexible(from, to, _XQ, "process");
            ViewData["lstUser"] = await _userBL.GetListUser(UserTypeModel.XQ);
            ViewData["lstBenhAnModel"] = await BenhAnModel.GetListBenhAnModel();
            ViewData["lstSampleResult"] = await _sampleBL.GetListSampleByCategory(_XQ);
            ViewData["lstDevice"] = await _deviceBL.GetList();

            // Pass the selected dates to the view
            ViewData["timeSearchFrom"] = from.ToString("yyyy-MM-dd");
            ViewData["timeSearchTo"] = to.ToString("yyyy-MM-dd");


            await this.Get_Count();

            return View();
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Get_Count()
        {
            var dateTimeNow = ToolBL.Get_DateNow();
            var defaultFrom = new DateTime(dateTimeNow.Year, dateTimeNow.Month, dateTimeNow.Day, 00, 00, 00);
            var defaultTo = new DateTime(dateTimeNow.Year, dateTimeNow.Month, dateTimeNow.Day, 23, 59, 59);

            // Try to get saved dates from session/cookies first
            var savedFromStr = HttpContext.Request.Cookies[SessionKeyModel._sessionTimeSearchFrom];
            var savedToStr = HttpContext.Request.Cookies[SessionKeyModel._sessionTimeSearchTo];

            DateTime from = defaultFrom;
            DateTime to = defaultTo;

            if (!string.IsNullOrEmpty(savedFromStr) && DateTime.TryParse(savedFromStr, out var savedFrom))
            {
                // Ensure time is set to 00:00:00 for the from date
                from = new DateTime(savedFrom.Year, savedFrom.Month, savedFrom.Day, 00, 00, 00);
            }
            if (!string.IsNullOrEmpty(savedToStr) && DateTime.TryParse(savedToStr, out var savedTo))
            {
                // Ensure time is set to 23:59:59 for the to date
                to = new DateTime(savedTo.Year, savedTo.Month, savedTo.Day, 23, 59, 59);
            }
            SaveSearchDatesToSession(from, to);

            var countGetSample = await _patientCDHABL.Get_CountPatient_New(from, to, true, false, false, _XQ);
            var countProcess = await _patientCDHABL.Get_CountPatient_New(from, to, false, true, false, _XQ);
            var countReturnResult = await _patientCDHABL.Get_CountPatient_New(from, to, false, false, true, _XQ);
            ViewData["countGetSample"] = countGetSample;
            ViewData["countProcess"] = countProcess;
            ViewData["countReturnResult"] = countReturnResult;

            return Content(countGetSample + ";" + countProcess + ";" + countReturnResult);
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Refresh()
        {
            var dateTimeNow = ToolBL.Get_DateNow();
            var defaultFrom = new DateTime(dateTimeNow.Year, dateTimeNow.Month, dateTimeNow.Day, 00, 00, 00);
            var defaultTo = new DateTime(dateTimeNow.Year, dateTimeNow.Month, dateTimeNow.Day, 23, 59, 59);

            // Try to get saved dates from session/cookies first
            var savedFromStr = HttpContext.Request.Cookies[SessionKeyModel._sessionTimeSearchFrom];
            var savedToStr = HttpContext.Request.Cookies[SessionKeyModel._sessionTimeSearchTo];

            DateTime from = defaultFrom;
            DateTime to = defaultTo;

            if (!string.IsNullOrEmpty(savedFromStr) && DateTime.TryParse(savedFromStr, out var savedFrom))
            {
                // Ensure time is set to 00:00:00 for the from date
                from = new DateTime(savedFrom.Year, savedFrom.Month, savedFrom.Day, 00, 00, 00);
            }
            if (!string.IsNullOrEmpty(savedToStr) && DateTime.TryParse(savedToStr, out var savedTo))
            {
                // Ensure time is set to 23:59:59 for the to date
                to = new DateTime(savedTo.Year, savedTo.Month, savedTo.Day, 23, 59, 59);
            }
            SaveSearchDatesToSession(from, to);

            ViewData["lstPatient"] = await _patientCDHABL.Get_ListPatientByPidOrSid_New(from, to, false, true, false, null, _XQ);

            return PartialView("_XQ_Process_ListPatient");
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Search(string pidorseq, DateTime timeSearchFrom, DateTime timeSearchTo)
        {
            // Save selected dates to session/cookies
            SaveSearchDatesToSession(timeSearchFrom, timeSearchTo);

            var from = new DateTime(timeSearchFrom.Year, timeSearchFrom.Month, timeSearchFrom.Day, 00, 00, 00).AddDays(-7);
            var to = new DateTime(timeSearchTo.Year, timeSearchTo.Month, timeSearchTo.Day, 23, 59, 59);
            ViewData["lstPatient"] = await _patientCDHABL.Get_ListPatientByPidOrSid_New(from, to, false, true, false, pidorseq, _XQ);

            return PartialView("_XQ_Process_ListPatient");
        }

        [HttpPost]
        [Authorize]
        public IActionResult SaveSearchDates(DateTime timeSearchFrom, DateTime timeSearchTo)
        {
            SaveSearchDatesToSession(timeSearchFrom, timeSearchTo);
            return Json(new { success = true });
        }

        // Helper method to save dates to session
        private void SaveSearchDatesToSession(DateTime timeSearchFrom, DateTime timeSearchTo)
        {
            try
            {
                CookieOptions cookieOptions = new CookieOptions()
                {
                    Expires = new DateTimeOffset(DateTime.Now.AddDays(1)) // Keep for 30 days
                };

                HttpContext.Response.Cookies.Append(SessionKeyModel._sessionTimeSearchFrom,
                    timeSearchFrom.ToString("yyyy-MM-dd"), cookieOptions);
                HttpContext.Response.Cookies.Append(SessionKeyModel._sessionTimeSearchTo,
                    timeSearchTo.ToString("yyyy-MM-dd"), cookieOptions);
            }
            catch { }
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> GetSample(long id)
        {
            var _userLogin = this.GetUserLogin();
            var _getSample = await _patientCDHABL.GetSample_ProcessResult_ReturnResult(id, true, false, false, _userLogin.Value, _XQ);
            return Content(_getSample.ToString());
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetPatientInfo(long id)
        {
            var _userLoginId = this.GetUserLogin();
            ViewData["userLoginId"] = _userLoginId;
            ViewData["lstUser"] = await _userBL.GetListUser(UserTypeModel.XQ);
            ViewData["lstBenhAnModel"] = await BenhAnModel.GetListBenhAnModel();
            ViewData["patientInfo"] = await _patientCDHABL.Get_PatientBySid(id);

            return PartialView("_XQ_Process_PatientInfo");
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetServiceForPatient(long patientId)
        {
            ViewData["lstResultCDHAs"] = await _resultCDHABL.GetListResultCDHAByPatientId(patientId, _XQ);
            ViewData["patientInfos"] = await _patientCDHABL.Get_PatientBySid(patientId);
            return PartialView("_XQ_Process_ListService");
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetSampleForService(long id)
        {
            var _sample = await _sampleBL.GetSample(id);
            var _item = new { Description = _sample.Description, Result = _sample.Result, Suggest = _sample.Suggest };
            return Json(_item);
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Get_Description_Result_Suggest_ForService(long id)
        {
            var _resultCDHA = await _resultCDHABL.GetResultCDHA(id);
            if (_resultCDHA != null)
            {
                var _lstItem = new List<object>() { new { Description = _resultCDHA.Description, Result = _resultCDHA.Result, Suggest = _resultCDHA.Suggest } };
                return Json(_lstItem);
            }
            else
            {
                return Json(null);
            }
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> SaveResult([FromBody] ResultCDHAModel resultCDHA)
        {
            var _saveResult = false;
            if (resultCDHA != null)
            {
                var _dateTime = ToolBL.Get_DateNow();
                var _userLogin = this.GetUserLogin();
                var _device = this.GetSession_Device();
                await _patientCDHABL.Update(resultCDHA.patientId, resultCDHA.returnResultTime, resultCDHA.userReturnResult, _userLogin.Value, _dateTime, _XQ);
                _saveResult = await _resultCDHABL.Update(resultCDHA, resultCDHA.userReturnResult, _dateTime, _device);
            }
            return Content(_saveResult.ToString());
        }

        // XQ Safe Valid & Print: never write Description/Result/Suggest during printing.
        // Users must save results explicitly through SaveResult before validation.
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> ValidPrint([FromBody] ResultCDHAModel resultCDHA)
        {
            return await ValidPrintMultiple(resultCDHA);
        }

        // Kept the endpoint name for compatibility with the existing XQ JS/signing flow.
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> ValidPrintMultiple([FromBody] ResultCDHAModel resultCDHA)
        {
            if (resultCDHA == null || resultCDHA.patientId <= 0 || resultCDHA.resultCDHAId <= 0)
                return BadRequest(new { message = "Thiếu bệnh nhân hoặc dịch vụ X-Quang." });

            var loginUserId = this.GetUserLogin();
            if (!loginUserId.HasValue || loginUserId.Value <= 0)
                return Unauthorized();

            // Verify that the selected ResultCDHA belongs to this patient AND XQ.
            var patientResults = await _resultCDHABL.GetListResultCDHAByPatientId(
                resultCDHA.patientId, _XQ);
            var savedResult = patientResults?.FirstOrDefault(x => x.Id == resultCDHA.resultCDHAId);
            if (savedResult == null)
                return BadRequest(new { message = "Dịch vụ không tồn tại, không thuộc bệnh nhân hoặc không phải X-Quang." });

            var folder = Path.Combine(_environment.WebRootPath, "pdf", "xq");
            if (string.IsNullOrWhiteSpace(savedResult.KeyResultForHis) ||
                Path.GetFileName(savedResult.KeyResultForHis) != savedResult.KeyResultForHis)
                return Conflict(new { message = "Dịch vụ chưa có mã lưu PDF hợp lệ." });

            var pdfFile = Path.Combine(folder, savedResult.KeyResultForHis + ".pdf");

            // A validated service is read-only: reprint its persisted PDF without revalidating
            // or overwriting any clinical result. If PDF was lost, regenerate from saved DB.
            if (savedResult.IsValidated == true && System.IO.File.Exists(pdfFile))
            {
                try
                {
                    var existingBytes = await System.IO.File.ReadAllBytesAsync(pdfFile);
                    if (existingBytes.Length > 0)
                        return Content(Convert.ToBase64String(existingBytes));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "XQ reprint read failed. ResultCDHAId={ResultId}", resultCDHA.resultCDHAId);
                    return StatusCode(500, new { message = "Không đọc được PDF đã Valid." });
                }
            }

            // Refuse to create a blank medical report. This action must never save editor data.
            if (string.IsNullOrWhiteSpace(savedResult.Description) &&
                string.IsNullOrWhiteSpace(savedResult.Result))
                return Conflict(new { message = "Dịch vụ chưa lưu mô tả/kết luận. Vui lòng mở từng dịch vụ và Lưu trước khi Valid & In." });

            var dateTime = ToolBL.Get_DateNow();
            if (savedResult.IsValidated != true)
            {
                if (!await _resultCDHABL.ValidateCDHAAsync(
                    resultCDHA, _XQ, loginUserId.Value, dateTime))
                    return Conflict(new { message = "Không thể Valid dịch vụ. Kiểm tra trạng thái Invalid, quyền thao tác hoặc dữ liệu." });
            }

            // Fresh load of persisted data AFTER validating; no call to ResultCDHABL.Update().
            var result = await _resultCDHABL.GetResultCDHAByPatientId_ForValidPrint(
                resultCDHA.resultCDHAId);
            if (result == null || result.PatientId != resultCDHA.patientId)
                return NotFound(new { message = "Không tìm thấy kết quả đã lưu để in." });

            try
            {
                if (resultCDHA.userReturnResult > 0)
                {
                    var returnUser = await _userBL.GetUser(resultCDHA.userReturnResult);
                    if (returnUser != null)
                        ViewData["ReturnUser"] = returnUser;
                }

                // Filter image IDs only in memory for the PDF. Never edit the database.
                if (resultCDHA.selectedImageIds != null &&
                    resultCDHA.selectedImageIds.Count > 0 && result.ImageCDHAs != null)
                {
                    var orderedIds = resultCDHA.selectedImageIds.Distinct().ToList();
                    var orderMap = orderedIds
                        .Select((id, idx) => new { id, idx })
                        .ToDictionary(x => x.id, x => x.idx);

                    result.ImageCDHAs = result.ImageCDHAs
                        .Where(img => orderMap.ContainsKey(img.Id))
                        .OrderBy(img => orderMap[img.Id])
                        .ToList();
                }

                ViewData["ResultCDHA"] = result;
                var service = _serviceBL.GetById(result.Service?.Id);
                ViewData["ServiceCDHA"] = service?.Result;

                var hospital = await _hospitalBL.GetHospital();
                var header = await this.RenderViewAsync("Header", hospital);
                var content = await this.RenderViewAsync("Content", hospital);
                var footer = await this.RenderViewAsync("Footer", hospital);
                var fileBase64 = await _toolBL.ExportPdf_Result(folder, pdfFile, header, content, footer);

                if (string.IsNullOrWhiteSpace(fileBase64))
                    return StatusCode(500, new { message = "Valid đã xử lý nhưng xuất PDF thất bại. Có thể in lại từ dữ liệu đã lưu." });

                return Content(fileBase64);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "XQ ValidPrint PDF generation failed. ResultCDHAId={ResultId}",
                    resultCDHA.resultCDHAId);
                return StatusCode(500, new { message = "Lỗi tạo PDF. Kết quả đã lưu không bị thay đổi." });
            }
        }
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Check_SelectDevice()
        {
            var _device = GetSession_Device();
            var _selectDevice = _device == null ? false : true;
            return Content(_selectDevice.ToString());
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> SelectDevice(long deviceId)
        {
            var _status = false;
            try
            {
                var _device = await _deviceBL.Get(deviceId);
                if (_device != null)
                {
                    var device = new Device() { Id = _device.Id, Code = _device.Code, Name = _device.Name, CodeBHYT = _device.CodeBHYT };
                    CookieOptions cookieOptions = new CookieOptions() { Expires = new DateTimeOffset(DateTime.Now.AddDays(1)) };
                    string value = JsonConvert.SerializeObject(device, Formatting.Indented,
                                   new JsonSerializerSettings() { ReferenceLoopHandling = ReferenceLoopHandling.Ignore });
                    HttpContext.Response.Cookies.Append(SessionKeyModel._sessionDeviceXQ, value, cookieOptions);
                    _status = true;
                }
            }
            catch { }
            return Content(_status.ToString());
        }

        public long? GetUserLogin()
        {
            long? userId = null;
            try
            {
                userId = long.Parse(HttpContext?.User?.Claims?.FirstOrDefault(p => p.Type == "UserId")?.Value);
            }
            catch { }
            return userId;
        }

        public Device GetSession_Device()
        {
            string _value = HttpContext.Request.Cookies[SessionKeyModel._sessionDeviceXQ];
            Device _device = null;
            if (!string.IsNullOrEmpty(_value))
            {
                _device = JsonConvert.DeserializeObject<Device>(_value);
            }
            return _device;
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> UploadHinh(IFormFile file, string resultCDHAId)
        {
            var guid = Guid.NewGuid();
            var _folder = Path.Combine(_environment.WebRootPath, "images", "result", "xq");
            var _imagePath1 = Path.Combine(_folder, resultCDHAId + "-" + guid + ".png");

            using var _stream = file.OpenReadStream();
            using var _image = Image.FromStream(_stream);
            var _saveImage = _toolBL.SaveImage(_folder, _imagePath1, _image);

            if (_saveImage)
            {
                var _imagePath = "/images/result/xq/" + resultCDHAId + "-" + guid + ".png";
                _saveImage = await _resultCDHABL.SaveImage(long.Parse(resultCDHAId), _imagePath, _imagePath1);
            }
            return Content(_saveImage.ToString());
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetImageForService(long id)
        {
            var _resultCDHA = await _resultCDHABL.GetResultCDHA(id);
            if (_resultCDHA != null)
            {
                var _lstItem = new List<object>();
                if (_resultCDHA.ImageCDHAs != null && _resultCDHA.ImageCDHAs.Count > 0)
                {
                    foreach (var item in _resultCDHA.ImageCDHAs)
                    {
                        _lstItem.Add(new { Id = item.Id, Name = item.ImagePath, Description = item.ResultCDHA.Description, Result = item.ResultCDHA.Result, Suggest = item.ResultCDHA.Suggest });
                    }
                }
                else
                {
                    _lstItem.Add(new { Description = _resultCDHA.Description, Result = _resultCDHA.Result, Suggest = _resultCDHA.Suggest });

                }
                return Json(_lstItem);
            }
            else
            {
                return Json(null);
            }
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> DeleteImageCDHA(long imageCDHAId)
        {
            var _imagePath1_resultCDHAId = await _resultCDHABL.DeleteImage(imageCDHAId);
            var _imagePath1 = string.Empty;
            var _resultCDHAId = string.Empty;
            if (!string.IsNullOrEmpty(_imagePath1_resultCDHAId))
            {
                _imagePath1 = _imagePath1_resultCDHAId.Split(';')[0];
                var _delete = _toolBL.DeleteImage(_imagePath1);
                if (_delete) _resultCDHAId = _imagePath1_resultCDHAId.Split(';')[1];
            }
            return Content(_resultCDHAId);
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> ScanFolderAndSyncImages(long resultCDHAId, string patientCode)
        {
            // 1) Thư mục CVS-03 export (đổi theo thực tế nếu khác)
            var xqFolder = Path.Combine(_environment.WebRootPath, "xq_export");
            if (!Directory.Exists(xqFolder)) return Content("False");

            // 2) Thư mục lưu dấu file đã import để tránh trùng
            var importedRoot = Path.Combine(xqFolder, "_imported");
            Directory.CreateDirectory(importedRoot);

            // 3) Chỉ nhận file ảnh
            var allowedExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff", ".webp" };

            // 4) Lấy các file ảnh ở ngay thư mục xq_export (không đệ quy)
            var candidates = Directory.EnumerateFiles(xqFolder, "*", SearchOption.TopDirectoryOnly)
                                      .Where(p => allowedExts.Contains(Path.GetExtension(p)))
                                      .OrderByDescending(p => new FileInfo(p).LastWriteTimeUtc)
                                      .ToList();

            if (candidates.Count == 0) return Content("False");

            // 5) Nơi lưu trữ cuối (web hiển thị)
            var destFolder = Path.Combine(_environment.WebRootPath, "images", "result", "xq");
            Directory.CreateDirectory(destFolder);

            var importedCount = 0;

            foreach (var src in candidates)
            {
                try
                {
                    // Đợi file upload/ghi xong (giữ nguyên util IsFileReady của bạn)
                    if (!IsFileReady(src))
                    {
                        Thread.Sleep(300);
                        if (!IsFileReady(src)) continue;
                    }

                    var guid = Guid.NewGuid().ToString("N");
                    var ext = Path.GetExtension(src);
                    var destName = $"{resultCDHAId}-{guid}{ext}";
                    var destPath = Path.Combine(destFolder, destName);

                    System.IO.File.Copy(src, destPath, overwrite: true);

                    // Lưu DB: web path + physical path
                    var webPath = "/images/result/xq/" + destName;
                    var ok = await _resultCDHABL.SaveImage(resultCDHAId, webPath, destPath);
                    if (ok)
                    {
                        importedCount++;

                        // 6) Move nguồn sang _imported/yyyyMMdd để đánh dấu đã dùng
                        var dayFolder = Path.Combine(importedRoot, DateTime.Now.ToString("yyyyMMdd"));
                        Directory.CreateDirectory(dayFolder);

                        var archived = Path.Combine(dayFolder, Path.GetFileName(src));
                        if (System.IO.File.Exists(archived))
                        {
                            var baseName = Path.GetFileNameWithoutExtension(archived);
                            archived = Path.Combine(dayFolder, $"{baseName}_{guid}{ext}");
                        }
                        System.IO.File.Move(src, archived);
                    }
                    else
                    {
                        // Nếu lưu DB thất bại, có thể xoá file đích để tránh rác (tuỳ nhu cầu)
                        // System.IO.File.Delete(destPath);
                    }
                }
                catch
                {
                    // Bỏ qua file lỗi, tiếp tục các file khác
                }
            }

            return Content(importedCount > 0 ? "True" : "False");
        }

        // helper: kiểm tra file đã sẵn sàng đọc (không còn bị lock)
        private bool IsFileReady(string path)
        {
            try
            {
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
                return fs.Length > 0;
            }
            catch { return false; }
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> UploadXQAndSync(long resultCDHAId, string patientCode, IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0) return Content("False");

                // 1) Lưu tạm file vào ecg_export
                var ecgExport = Path.Combine(_environment.WebRootPath, "xq_export");
                Directory.CreateDirectory(ecgExport);

                var ext = Path.GetExtension(file.FileName);
                var tmpName = $"{file.FileName}";
                var savePath = Path.Combine(ecgExport, tmpName);

                using (var fs = new FileStream(savePath, FileMode.Create))
                {
                    await file.CopyToAsync(fs);
                }

                // 2) Gọi lại logic sync đã có (lọc theo yyMMdd-code-00-RES-)
                //    Bạn đã triển khai ScanFolderAndSyncImages(...) ở bước trước
                //    Ta tái sử dụng bằng việc "giả" một POST nội bộ:
                //    Ở đây gọi trực tiếp hàm private thì tiện hơn, nhưng để tối giản, ta gọi lại action qua code:
                //    => đơn giản nhất: return Content("True") để FE gọi tiếp ScanFolderAndSyncImages.
                return Content("True");
            }
            catch
            {
                return Content("False");
            }
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetUserInfo(long userId)
        {
            var u = await _userBL.GetUser(userId);
            if (u == null) return Json(null);

            // Trả về các field bạn cần dùng ở UI/PDF
            return Json(new
            {
                u.Name,
                u.Active,
                u.MaBHYT,
                u.Cccd,
                u.Cks
            });
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> SaveSignStoreIdForResultCDHA(long resultCDHAId, long signStoreId)
        {
            var _dateTime = ToolBL.Get_DateNow();
            var _userLogin = this.GetUserLogin();

            if (resultCDHAId <= 0 || signStoreId < 0)
                return BadRequest("resultCDHAId hoặc signStoreId không hợp lệ.");

            try
            {
                // Gọi BL để lưu (giả định chữ ký: UpdateSignStoreId_CKS(long id, string signStoreId))
                var ok = await _resultCDHABL.UpdateSignStoreId_CKS(resultCDHAId, signStoreId, _userLogin.Value, _dateTime);
                if (ok == true)
                {
                    var _resultCDHA = await _resultCDHABL.GetResultCDHA(resultCDHAId);
                    var _keyResult = _resultCDHA.KeyResultForHis;
                    return Json(new { success = true, keyResult = _keyResult });
                }
                else
                {
                    return Json(new { success = false, message = "Lỗi lưu signStoreId." });
                }

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SaveSignStoreIdForResultCDHA failed");
                return StatusCode(500, "Lỗi lưu signStoreId.");
            }
        }
    }
}

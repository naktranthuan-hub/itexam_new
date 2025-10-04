var uploadControl = null;
var fileNumber = 0;
var fileName = "";
var startDate = null;
var isDisable = true;
$(function () {

});

const Swal_popUp2 = Swal.mixin({
    html: 'Đang kiểm tra tệp!',
    allowOutsideClick: false,
    showConfirmButton: false,
    confirmButtonText:'Đóng',
    icon:'info',
});
function onbtnUploadClick(e) {
    var khoaDoiTraLoi = (thoigianconlai <= 0 || !allow_lambai);
    if (khoaDoiTraLoi) {
        khoaTraLoi();
    }
    else {
        uploadControl = window['uploadControl' + e.dataset.chitietbangdiemid];
        uploadControl.UploadFile();
    }
}
function onTextChanged(s, e) {
    var khoaDoiTraLoi = (thoigianconlai <= 0 || !allow_lambai);
    if (khoaDoiTraLoi) {
        khoaTraLoi(); return;
    }
    
    var fileName = s.mainElement.dataset.filename;
    var fileExt = s.mainElement.dataset.fileext;
    uploadControl = window['uploadControl' +s.mainElement.dataset.chitietbangdiemid];
    var chiTietBangDiemId = getChiTietBangDiemId();

    setOriginFileName();
    if (s.GetSelectedFiles().length > 0) {
        //Xử lý hủy bỏ đã trả lời cho btn
        btn.removeClass("traloi");
        clearInfo();
        //Lấy tên file và đuôi mở rộng của file
        s.fileInfosCache.fileInfos[0][0].fileName = fileName + fileExt;
        s.mainElement.dataset.originalfilename = s.GetFileNames()[0];
        //Quá trình kiểm tra file và xóa file cũ
        $.ajax({
            url: 'LamBaiv2/CheckFileExists',
            method: 'POST',
            data: { fileName: fileName + fileExt, delete: true },
            beforeSend: function () {
                Swal_popUp2.fire();
            },
            success: function (response) {
                Swal.fire({
                    html: `<span style="">${response.message}</span>`,
                    icon: 'success',
                    showConfirmButton: true,
                    allowOutsideClick: false,
                }).then((result) => {
                    let timerInterval;
                    Swal.fire({
                        html: `<span style="">Upload file automatic in <b></b> second(s).</span>`,
                        icon: 'success',
                        timer: 3000,
                        timerProgressBar: true,
                        showConfirmButton: false,
                        allowOutsideClick: false,
                        didOpen: () => {
                            Swal.showLoading();
                            const timer = Swal.getPopup().querySelector("b");
                            let secondsLeft = 3;
                            timer.textContent = secondsLeft;
                            timerInterval = setInterval(() => {
                                secondsLeft--;
                                timer.textContent = secondsLeft;
                                if (secondsLeft <= 0) {
                                    clearInterval(timerInterval);
                                }
                            }, 1000);
                        },
                        willClose: () => {
                            clearInterval(timerInterval);
                            var e = {}; // Tạo object e nếu cần
                            e.dataset = { chitietbangdiemid: chiTietBangDiemId };
                            onbtnUploadClick(e);
                        }
                    }).then((result) => {
                        if (result.dismiss === Swal.DismissReason.timer) {
                            console.log("I was closed by the timer");
                        }
                    });
                });
            },
            error: function (err) {
                Swal.update({
                    html: `<span style="">${response.message}</span>`,
                    icon: 'error',
                    showConfirmButton: true,
                    allowOutsideClick: true,
                });
            },
        });
    }
    
    setDisableUploadButton(s.GetSelectedFiles().length > 0, chiTietBangDiemId);
}
function getOriginFileName() {
    return uploadControl.GetFileNames()[0];
}
function getChiTietBangDiemId() {
    return uploadControl.mainElement.dataset.chitietbangdiemid;
}
function getQuizId() {
    return uploadControl.mainElement.dataset.quizid;
}
function setOriginFileName() {
    var v = document.getElementById("originFileName" + getChiTietBangDiemId());
    if (v.dataset.chitietbangdiemid == getChiTietBangDiemId()) {
        v.value = getOriginFileName();
    }
}
function setDisableUploadButton(disabled, chitietbangdiemid) {
    const btn = document.getElementById("btnUpload_" + chitietbangdiemid);
    //btn.disabled = !disabled;
    var khoaDoiTraLoi = (thoigianconlai <= 0 || !allow_lambai);
    btn.disabled = (!disabled || khoaDoiTraLoi);
}
function onUploadComplete(s, e) {
    pcProgress.Hide();
    batdautinhgio = true;
    if (!s.uploadManager.isInCallback) return;
    if (s.uploadManager.isCancel) {
        Swal.fire("Hủy quá trình tải tệp");
        return;
    }
    if (!e.isValid) {
        console.error("Lỗi upload:", e.errorText);
        alert("Đã xảy ra lỗi khi upload file: " + e.errorText);
    } else {
        try {
            var result = JSON.parse(e.callbackData);
            if (result.success) {
                $.ajax({
                    method: "GET",
                    url: "LamBaiv2/GetResultFileAsync",
                    data: { resultStr: result.fileId },
                    beforeSend: function () {
                        Swal_popUp2.fire({
                            html: "Đang tạo thông tin tệp",
                            showConfirmButton: false
                        });
                    },
                    success: function (data) {
                        changeNoiDungTraLoi_(s.mainElement.dataset.quizid, data);
                        btn.addClass("traloi");
                        setInfo(JSON.parse(data));
                        Swal_popUp2.close();
                    },
                })
                
            } else {
                Swal.fire(result.Message || "Upload thất bại");
            }
        } catch (ex) {
            console.error("Lỗi khi xử lý kết quả:", ex);
            Swal.fire("Upload thành công nhưng có lỗi khi xử lý kết quả");
            console.log("CallbackData:", e.callbackData);
        }
    }
}
function setInfo(data) {
    const cTId = getChiTietBangDiemId();
    const name = document.getElementById("lblFileName" + cTId);
    const size = document.getElementById("lblFileSize" + cTId);
    const time = document.getElementById("lblTimeUpload" + cTId);
    const originname = document.getElementById("lblOriginFileName" + cTId);
    const previewLink = document.getElementById("lblPreview" + cTId);
    name.innerHTML = data.fileName;
    size.innerHTML = GetContentLengthString(data.fileSize);
    time.innerHTML = data.timeUpload;
    originname.innerHTML = data.originalFileName;
    previewLink.innerHTML = `<a href="${data.previewLink}" target="_blank">Xem</a>`;
}
function clearInfo() {
    const cTId = getChiTietBangDiemId();
    const name = document.getElementById("lblFileName" + cTId);
    const size = document.getElementById("lblFileSize" + cTId);
    const time = document.getElementById("lblTimeUpload" + cTId);
    const originname = document.getElementById("lblOriginFileName" + cTId);
    const previewLink = document.getElementById("lblPreview" + cTId);
    name.innerHTML = "";
    size.innerHTML = "";
    time.innerHTML = "";
    originname.innerHTML  = "";
    previewLink.innerHTML = "";
    changeNoiDungTraLoi_(getQuizId(), _chuaTraLoi);
}
function onUploadStart(s, e) {
    startDate = new Date();
    batdautinhgio = false;
    ClearProgressInfo();
    showProgress(s);
}
function showProgress(s) {
    uploadControl = window[s.name];
    pcProgress.Show();
}


// Progress Dialog
function onUploadingProgressChanged(s,args) {
    if (!pcProgress.IsVisible())
        return;
    if (args.currentFileName != fileName) {
        fileName = args.currentFileName;
        fileNumber++;
    }
    SetCurrentFileUploadingProgress(args.currentFileName, args.currentFileUploadedContentLength, args.currentFileContentLength);
    progress1.SetPosition(args.currentFileProgress);
    SetTotalUploadingProgress(fileNumber, args.fileCount, args.uploadedContentLength, args.totalContentLength);
    UpdateProgressStatus(args.uploadedContentLength, args.totalContentLength);
}
function SetCurrentFileUploadingProgress(fileName, uploadedLength, fileLength) {
    lblFileName.innerHTML=("Current File Progress: " + fileName);
    lblFileName.parentElement.title = fileName;
    lblCurrentUploadedFileLength.innerHTML=(GetContentLengthString(uploadedLength) + " / " + GetContentLengthString(fileLength));
}
function SetTotalUploadingProgress(number, count, uploadedLength, totalLength) {
    lblUploadedFiles.innerHTML=("Total Progress: " + number + ' of ' + count + " file(s)");
    lblUploadedFileLength.innerHTML=(GetContentLengthString(uploadedLength) + " / " + GetContentLengthString(totalLength));
}
function ClearProgressInfo() {
    SetCurrentFileUploadingProgress("", 0, 0);
    progress1.SetPosition(0);
    SetTotalUploadingProgress(0, 0, 0, 0);
    lblProgressStatus.innerHTML=('Elapsed time: 00:00:00 &ensp; Estimated time: 00:00:00 &ensp; Speed: ' + GetContentLengthString(0) + '/s');
    fileNumber = 0;
    fileName = "";
}
function UpdateProgressStatus(uploadedLength, totalLength) {
    var currentDate = new Date();
    var elapsedDateMilliseconds = currentDate - startDate;
    var speed = uploadedLength / (elapsedDateMilliseconds / 1000);
    var elapsedDate = new Date(elapsedDateMilliseconds);
    var elapsedTime = GetTimeString(elapsedDate);
    var estimatedMilliseconds = Math.floor((totalLength - uploadedLength) / speed) * 1000;
    var estimatedDate = new Date(estimatedMilliseconds);
    var estimatedTime = GetTimeString(estimatedDate);
    var speed = uploadedLength / (elapsedDateMilliseconds / 1000);
    lblProgressStatus.innerHTML=('Elapsed time: ' + elapsedTime + ' &ensp; Estimated time: ' + estimatedTime + ' &ensp; Speed: ' + GetContentLengthString(speed) + '/s');
}
function GetContentLengthString(contentLength) {
    var sizeDimensions = ['bytes', 'KB', 'MB', 'GB', 'TB'];
    var index = 0;
    var length = contentLength;
    var postfix = sizeDimensions[index];
    while (length > 1024) {
        length = length / 1024;
        postfix = sizeDimensions[++index];
    }
    var numberRegExpPattern = /[-+]?[0-9]*(?:\.|\,)[0-9]{0,2}|[0-9]{0,2}/;
    var results = numberRegExpPattern.exec(length);
    length = results ? results[0] : Math.floor(length);
    return length.toString() + ' ' + postfix;
}
function GetTimeString(date) {
    var timeRegExpPattern = /\d{1,2}:\d{1,2}:\d{1,2}/;
    var results = timeRegExpPattern.exec(date.toUTCString());
    return results ? results[0] : "00:00:00";
}

//#region Dành cho các dạng câu hỏi khác trong tự luận
var oldLink = null,oldValue=null;
function linkOnChange(e) {
    var khoaDoiTraLoi = (thoigianconlai <= 0 || !allow_lambai);
    if (!khoaDoiTraLoi) {
        var now = new Date();
        var value = `{"fileId":"${e.value}","fileName":"Link","fileSize":"","timeUpload":"${now.toLocaleDateString() + " " + now.toLocaleTimeString()}","originalFileName":""}`;
        if (isValidYoutubeUrl(e.value)) {
            changeNoiDungTraLoi_(e.dataset.quizid, value);
            btn.addClass("traloi");
            oldLink = e.value;
        } else {
            guiThongBao("Link Youtube bạn gửi không đúng định đạng!", 'warning', false);
            document.getElementById(`tuluan-link-input-${e.dataset.quizid}`).value = oldLink;
            return;
        }
    }
    else {
        khoaTraLoi();
        document.getElementById(`tuluan-link-input-${e.dataset.quizid}`).value = oldLink;
    }
}
function shortAnswerChange(e) {
    var khoaDoiTraLoi = (thoigianconlai <= 0 || !allow_lambai);
    if (!khoaDoiTraLoi) {
        var now = new Date();
        var value = `{"fileId":"${e.value}","fileName":"shortAnswer","fileSize":"","timeUpload":"${now.toLocaleDateString() + " " + now.toLocaleTimeString()}","originalFileName":""}`;
        changeNoiDungTraLoi_(e.dataset.quizid, value);
        btn.addClass("traloi");
        oldValue = e.value;
    }
    else {
        khoaTraLoi();
        document.getElementById(`tuluan-shortAnswer-input-${e.dataset.quizid}`).value = oldValue;
    }
}
function isValidYoutubeUrl(url) {
    var regex = /^https?:\/\/(?:www\.)?(?:youtube\.com\/(?:watch\?v=|embed\/|v\/)|youtu\.be\/)([a-zA-Z0-9_-]{11})\??[^\s]*$/;
    return regex.test(url);
}
//#endregion
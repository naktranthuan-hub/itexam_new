var connectionId = "";
var progressBar, progressBarTitle;
const Swal_popUp = Swal.mixin({
    title: 'Đang chuẩn bị file...',
    html: `<div class="progress">
             <div id="progressbar" class="progress-bar" role="progressbar" style="width: 0%;" aria-valuenow="0" aria-valuemin="0" aria-valuemax="100">0%</div>
           </div>`,
    allowOutsideClick: false,
    showConfirmButton: false,
    onBeforeOpen: () => {
        Swal.showLoading();
    },
    didOpen: () => {
        progressBar = Swal.getHtmlContainer().querySelector('#progressbar');
        progressBarTitle = Swal.getTitle();
    }
});
$(function () {
    
    const fileUploadHub = $.connection.fileUploadHub;
    $.connection.hub.start().then(() => {
        fileUploadHub.server.getConnectionId().done((id) => {
            connectionId = id;
            console.log("Connection ID:", connectionId);
        });
    })

    fileUploadHub.client.updateProgressbar = function (percent) {
        progressBarTitle.textContent = `Đang tải file lên...`;
        progressBar.style.width = percent + '%';
        progressBar.setAttribute('aria-valuenow', percent + '%');
        progressBar.innerHTML = percent + '%';
    }
})
function fileInputChange(e) {

    const input = document.getElementById("tuluan-file-input-" + e.dataset.quizid);
    const fileName = input.files.length > 0 ? input.files[0].name : 'Chưa chọn tệp.';
    const btnUpload = document.getElementById('btnUpload-' + e.dataset.quizid);
    // Reset hoàn toàn button
    const newBtn = btnUpload.cloneNode(true);
    btnUpload.parentNode.replaceChild(newBtn, btnUpload);

    const currentBtn = document.getElementById('btnUpload-' + e.dataset.quizid);

    const handleUploadClick = function () {
        const file = input.files[0];
        const formData = new FormData();
        formData.append('file', file);
        formData.append('chiTietBangDiemId', e.dataset.chitietbangdiemid)
        $.ajax({
            method: "POST",
            data: formData,
            url: "/bai-lam/uploadfile",
            headers: {
                'Connection-ID': connectionId,
            },
            contentType: false,
            processData: false,
            beforeSend: function () {
                currentBtn.disabled = true;
                input.disabled = true;
                input.previousElementSibling.classList.add("disabled");
                currentBtn.innerHTML = `Đang tải tệp lên <span class="spinner-border spinner-border-sm spinner-${e.dataset.quizid}"></span>`;

                Swal_popUp.fire();
            },
            success: function (data) {
                if (data.success) {
                    changeNoiDungTraLoi_(e.dataset.quizid, data.fileId);
                    document.getElementById('tuluan-buoc3-' + e.dataset.quizid).classList.remove('d-none');
                    btn.addClass("traloi");
                } else {
                    Swal.fire(`${data.message}`);
                }

                currentBtn.disabled = false;
                input.disabled = false;
                input.previousElementSibling.classList.remove("disabled");
                currentBtn.parentElement.classList.add('d-none')
                currentBtn.innerHTML = `Lưu tệp bài làm <span class="spinner-border spinner-border-sm d-none spinner-${e.dataset.quizid}"></span>`;
            },
            error: function (err) {
                console.log(err);
            },
            complete: function () {
                currentBtn.removeEventListener('click', handleUploadClick);
                progressBar.style.width = '100%';
                progressBar.setAttribute('aria-valuenow', 100 + '%');
                progressBar.innerHTML = 100 + '%';
            }
        });
    };

    if (input.files.length > 0) {
        var fileExtension = fileName.substring(fileName.lastIndexOf('.')).toLowerCase();
        if (fileExtension != e.dataset.filetype) {
            guiThongBao(`Cần phải chọn tệp tin *${e.dataset.filetype}`, 'error', true);
            input.value = null;
            return;
        }
    }

    if (input.files.length > 0) {
        var khoaDoiTraLoi = (thoigianconlai <= 0 || !allow_lambai);
        if (!khoaDoiTraLoi) {// || khoaDoiTraLoi) {
            currentBtn.parentElement.classList.remove('d-none');
            currentBtn.addEventListener('click', handleUploadClick);
            document.getElementById('file-name-' + e.dataset.quizid).textContent = fileName;
        }
        else {
            khoaTraLoi();
        }
    }
    else {
        currentBtn.parentElement.classList.add('d-none');
        guiThongBao("Chưa chọn tệp tin bài làm!", 'error', true);
    }
}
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

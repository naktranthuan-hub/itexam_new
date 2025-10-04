//Các hàm trong bài làm version 2
function desktop_mobile_change_mode(e) {
    const quizId = e.dataset.quizid, chitietId = e.dataset.chitietbangdiemid;
    const desktop = $(`.question_${quizId}.dragword.desktop`);
    const mobile = $(`.question_${quizId}.dragword.mobile`);
    const dapan = $(`.dapan_${quizId}`);
    const mode = dapan.data("mode");
    const btnChangeMode = $(`#NoiDung-${quizId} .d_m_changemode`);
    if (mode == "desktop") {
        mobile.show();
        desktop.hide();
        dapan.data("mode", "mobile");
        btnChangeMode[0].innerText = "📱";
    }
    else {
        desktop.show();
        mobile.hide();
        dapan.data("mode", "desktop");
        btnChangeMode[0].innerText = "💻";
    }
}
function resetDragQuestion(e) {
    var quizId = e.dataset.quizid, chitietId = e.dataset.chitietbangdiemid;
    $(`div [data-id='${quizId}'] .dapan`)
        .load(`/LamBaiV2/partDragWord?idCauHoi=${quizId}&chiTietBangDiemId=${chitietId}`,
            function () {
                initDragWord(quizId);
                changeNoiDungTraLoi_(quizId, "@@Chưa trả lời");
                $(`#btnSTT${thuTuCauHoi}`).removeClass("traloi");
            });
}
function resetConnectQuestion(e) {
    var quizId = e.dataset.quizid, chitietId = e.dataset.chitietbangdiemid;
    $(`div [data-id='${quizId}'] .dapan`)
        .load(`/LamBaiV2/partGhepNoi?idCauHoi=${quizId}&chiTietBangDiemId=${chitietId}`,
            function () {
                changeNoiDungTraLoi_(quizId, "@@Chưa trả lời");
                $(`#btnSTT${thuTuCauHoi}`).removeClass("traloi");
            });
}
function capNhatDuLieuLamBai() {
    $.ajax({
        url: '/LamBaiv2/capNhatDuLieuBaiLam',
        type: "POST",
        data: { maBangDiem: mabd, thoiGianConLai: thoigianconlai, chiTietBangDiems: storedDataChiTiet },
        success: function (data) {
            console.log("Lưu thành công");
        },
        error: function (err) {
            console.log(err.responseText);
        }
    })
}
function chamDiem() {
    $.ajax({
        url: '/LamBaiv2/ChamDiem',
        type: "POST",
        dataType: 'json',
        data: { maBangDiem: mabd, thoiGianConLai: thoigianconlai, chiTietBangDiems: storedDataChiTiet },
        beforeSend: function () {
            Swal.fire({
                title: "Đã xác nhận nộp bài",
                text: "Đang tiến hành gửi bài làm về máy chủ",
                icon: "success",
                showCancelButton: false,
                showConfirmButton: false,
                allowOutsideClick: false,
            })
        },
        success: function (data) {
            if (data.success !=undefined && data.success == false) hienThiDiem(data.message, "Thông báo");
            else if (data.hienThiDiem == true)
                hienThiDiem(data.diem, 'Congratulations');
            else
                hienThiDiem("Bạn đã nộp bài", "Congratulations");
            disableDragWord();//Khóa không được sử dụng kéo thả
            disableSelect();//Khóa không được sử dụng select
            allow_lambai = false;
            //Xử lý sau khi chấm điểm
            //Xử lý đổi màu các button số thứ tự
            if (data.hienThiDiem == true) {
                doiMauButtonSTT(data.noiDungDaChamDiems);
                //Xử lý chọn đáp án đúng
                xuLyDapAn(data.noiDungDaChamDiems);
                $("#btnNopBai").addClass("disabled");
            }
        },
        error: function (err) {
            console.log(err.responseText);
        }
    })
}
function hienThiDiem(diem, hoTen) {
    Swal.fire({
        html: `<div class="purples">${hoTen}</br><span class="diem mint">${diem} points</span></div>`,
        showCancelButton: false,
        showConfirmButton: false,
        allowOutsideClick: true,
        //width:"49%",
        backdrop: true,
        background:"#fff url(../../Content/Image/pngkit_gold-picture-frame.png) right bottom no-repeat",
        customClass: {
            confirmButton: "background-primary",
            cancelButton: "background-danger",
            popup:"hienthidiem",
        },
        didOpen: () => {
            // Bắt đầu hiệu ứng pháo hoa khi popup mở
            animate();
        },
        willClose: () => {
            // Tắt pháo hoa khi popup đóng
            canvas.remove();
        }
    });
}
function doiMauButtonSTT(noiDungDaChamDiems) {

    $.each(noiDungDaChamDiems, (i, v) => {
        if (v.chuaTraLoi == true)
            $(`#btnSTT${i + 1}`).addClass("chuatraloi");
        else if (v.dung_sai == true)
            $(`#btnSTT${i + 1}`).addClass("traloidung");
        else
            $(`#btnSTT${i + 1}`).addClass("traloisai");
    })
}
function xuLyDapAn(noiDungDaChamDiems) {
    var allOptions;
    $.each(noiDungDaChamDiems, (i, v) => {
        switch (v.quizType) {
            case quizType.MotLuaChon:
                dapAnMotLuaChon(v,storedDataChiTiet[i+1].DapAnHocSinhChon);
                break;
            case quizType.NhieuLuaChon:
                dapAnNhieuLuaChon(v, storedDataChiTiet[i + 1].DapAnHocSinhChon);
                break;
            case quizType.GhepNoi:
                dapAnGhepNoi(v, storedDataChiTiet[i + 1].DapAnHocSinhChon);
                break;
            case quizType.SapXep:
                dapAnSapXep(v, storedDataChiTiet[i + 1].DapAnHocSinhChon);
                break;
            case quizType.TuLuan:
                break;
            case quizType.DragWord:
                dapAnDragWord(v, storedDataChiTiet[i + 1].DapAnHocSinhChon);
                break;
            case quizType.TrueFalse:
                dapAnTrueFalse(v,storedDataChiTiet[i + 1].DapAnHocSinhChon);
            default: break;
        }
    })
}
function dapAnTrueFalse(noiDung, dapAnHocSinhChon) {
    if (noiDung.dapAn == _chuaTraLoi) return;
    //if (noiDung.dung_sai == true) btn.addClass("traloidung"); else btn.addClass("traloisai");
    var r1, v1, r2, v2;
    [r1, v1] = noiDung.dapAn.split('╥');
    [r2, v2] = dapAnHocSinhChon.split('╥');

    var p1 = r1.split('ß').map((r, i) => { return { text: r, value: v1.split('ß')[i] }; });
    var p2 = r2.split('ß').map((r, i) => { return { text: r, value: v2.split('ß')[i] }; });
    p1.forEach((v, i) => {
        var _p2 = p2.find(x => x.text == v.text);
        var tlParent = $(`select[quizid='${noiDung.CauHoiId}'][data-traloi='${v.text}']`).parent()
        if (_p2 != undefined) {
            if (_p2.value == -1 || _p2.value == "-1") {
                $(`select[quizId='${noiDung.CauHoiId}'][data-traloi='${v.text}']`).addClass("chuatraloi-bg");
            }
            else if (_p2.value == v.value) {
                $(`select[quizId='${noiDung.CauHoiId}'][data-traloi='${v.text}']`).addClass("traloidung-bg");
                tlParent.addClass('select-traloidung');
            }
            else {
                $(`select[quizId='${noiDung.CauHoiId}'][data-traloi='${v.text}']`).addClass("traloisai-bg");
                tlParent.addClass('select-traloisai');
            }
        }
        else {
            $(`select[quizId='${noiDung.CauHoiId}'][data-traloi='${v.text}']`).addClass("chuatraloi-bg");
        }
    })
}
function dapAnMotLuaChon(noiDung, dapAnHocSinhChon) {
    var elDapAn, elDapAnHocSinhChon;
    elDapAn = $(`input[quizId='${noiDung.CauHoiId}'][value='${noiDung.dapAn}']`);
    elDapAnHocSinhChon = $(`input[quizId='${noiDung.CauHoiId}'][value='${dapAnHocSinhChon}']`);
    if (noiDung.dung_sai == true) {
        elDapAn.labels().addClass("dapAnDung");
    }
    else {
        elDapAnHocSinhChon.labels().addClass("dapAnSai");
        elDapAnHocSinhChon.parent().addClass("traloisai-bg");
        elDapAn.labels().addClass("dapAnDung");
        elDapAn.parent().addClass("traloidung-bg");
    }
}
function dapAnNhieuLuaChon(noiDung, dapAnHocSinhChon) {
    var elDapAn, elDapAnHocSinhChon;
    
    if (noiDung.dung_sai == true) {
        $.each(noiDung.dapAn.split('╥'), (i, v) => {
            elDapAn = $(`input[quizId='${noiDung.CauHoiId}'][value='${v}']`);
            elDapAn.labels().addClass("dapAnDung");
        })
    }
    else {
        var das = noiDung.dapAn.split('╥');
        var lstDaHS = dapAnHocSinhChon.split('╥');
        $.each(das, (i, v) => {
            if (i > 0) {
                elDapAn = $(`input[quizId='${noiDung.CauHoiId}'][value='${v}']`);
                if (lstDaHS.includes(v)) {
                    elDapAn.labels().addClass("dapAnDung");
                }
                else {
                    elDapAn.labels().addClass("dapAnDung");
                    elDapAn.parent().addClass("traloidung-bg");
                }
            }
        })
        $.each(lstDaHS, (i, v) => {
            if (!das.includes(v)) {
                elDapAnHocSinhChon = $(`input[quizId='${noiDung.CauHoiId}'][value='${v}']`);
                elDapAnHocSinhChon.labels().addClass("dapAnSai");
                elDapAnHocSinhChon.parent().addClass("traloisai-bg");
            }
        })
    }
}
function dapAnDragWord(noiDung, dapAnHocSinhChon) {
    var dragWords = $(`.draggable-word_${noiDung.CauHoiId}`);
    var lstDaHS = dapAnHocSinhChon.split('ß');
    //Make dataset
    var dropZones = $(`.dropzone-answer-${noiDung.CauHoiId}`);
    $.each(dropZones, (i, v) => {
        if (lstDaHS[i] != "0") {
            v.dataset.answer = lstDaHS[i];
            $.each(dragWords, (wi, wv) => {
                if (wv.textContent == v.dataset.answer)
                    v.dataset.dragelement = wv.id;
            });
        }
    });
    dropZones = $(`.dropzone-answer-${noiDung.CauHoiId}`).map((i, v) => {
        return { answer: v.dataset.answer, id: v.dataset.dragelement };
    });
        
    var dapAns = noiDung.dapAn.split('ß');
    //Xử lý trong khu vực dropZone
    $.each(dropZones, (i, v) => {
        if (v.id != "") {
            if (v.answer == dapAns[i]) {
                $(`#${v.id}`).addClass("traloidung");
                $(`#${v.id}`).addClass(`da${i + 1}`);
            } else {
                $(`#${v.id}`).addClass("traloisai");
            }
            $(`#${v.id}`).addClass("ui-draggable-disabled");
        }
    });
    //Xử lý trong khu vực dragWord
    dragWords = $(`.draggable-word_${noiDung.CauHoiId}:not(.traloidung):not(.traloisai)`);
    $.each(dragWords, (i, v) => {
        if (!/traloidung|traloisai/.test(v.className)) {
            $.each(dapAns, (di, dv) => {
                if (v.textContent == dv) {
                    v.classList.add("traloidung");
                    v.classList.add(`da${di + 1}`);
                }
            })
        }
    });
}
function dapAnSapXep(noiDung, dapAnHocSinhChon) {
    var dahs = dapAnHocSinhChon.split('ß');
    var el;
    $.each(noiDung.dapAn.split('ß'), (i, v) => {
        el = $(`div[name='luachon-${noiDung.CauHoiId}']:contains('${v}')`).children();
        if (dahs.length > 1 && dahs[i] != v) {
            el.addClass("traloisai");
        }
        else {
            if (dahs == _chuaTraLoi)
                el.addClass("traloisai");
            else
                el.addClass("traloidung");
        }
        el.parent().attr("after_content", `${i+1}`);
    })
}
function dapAnGhepNoi(noiDung, dapAnHocSinhChon) {
    var dahs=dapAnHocSinhChon.split('ß').map((v, i) => {
        if (v == _chuaTraLoi) return _chuaTraLoi;
        return v.split('╥')[1];
    });
    var das = noiDung.dapAn.split('ß').map((v, i) => {
        return v.split('╥')[1];
    });
    var el;
    $.each(das, (i, v) => {
        el = $(`div[name='luachon-${noiDung.CauHoiId}']:contains('${v}')`);
        if (das[i] == dahs[i]) el.addClass("traloidung");
        else el.addClass("traloisai");
        el.parent().attr("after_content", `${i + 1}`);
        el.attr("after_content", `${i + 1}`);
    });
    return false;
}
function customPopup(title,text) {
    Swal.fire({
        title: title,
        text: text,
        icon: 'info',
        showCancelButton: false,
        showConfirmButton: false,
        allowOutsideClick: false,
        customClass: {
            confirmButton: "background-primary",
            cancelButton: "background-danger",
        }
    });
}
function guiThanhCong() {
    Swal.fire({
        title: 'Dữ liệu đã được tải xong',
        text: 'Click "OK" để bắt đầu làm bài',
        icon: 'success',
        showConfirmButton:false,
        allowOutsideClick: false,
        customClass: {
            confirmButton: "background-primary",
            cancelButton: "background-danger",
        }
    }).then((result)=>{
        if (result.isConfirmed) {
            //Tạo thời gian còn lại của bài làm
            var t = localStorage.getItem(hs + mabd); if (t == null) t= 36000; else t= parseInt(t);
            thoigianconlai = Math.min(thoigianconlai, t);
            localStorage.setItem(hs + mabd, thoigianconlai);
            batdautinhgio = true;
            $("#btnSTT1").trigger("click");
        }
    });
}
async function guiLoi(text) {
    const res = await Swal.fire({
        title: 'Lỗi',
        text: text,
        icon: 'error',
        allowOutsideClick: true,
        backdrop: true
    });
    return res.isConfirmed;
}
async function guiThongBao(text,icon='success',toast=false) {
    const res = await Swal.fire({
        html: text,
        width:500,
        icon: icon,
        toast:toast,
        showConfirmButton:false,
        position: 'center',
        timer: 2000,
        timerProgressBar: true,
        //background: '#ff000042',
        backdrop: false

    });
    return res.isConfirmed;
}
///Thông báo lưu
function luuCauHoi(thuTuCauHoi, chiTietBangDiemId, noiDungTraLoi) {
    Swal.fire({
        html: `<span style="color:white">Câu hỏi <b>\"${thuTuCauHoi}\"</b> đã được lưu!</span>`,
        icon: 'success',
        width: 400,
        showConfirmButton: false,
        toast: true,
        position: 'bottom-start',
        timer: 1000,
        background: '#03a4ed',
    });
    //Gọi API lưu câu hỏi trực tuyến
    $.ajax({
        url: "LamBaiv2/Save1Cau",
        type: 'POST',
        data: { chiTietBangDiemId: chiTietBangDiemId, noiDungTraLoi: noiDungTraLoi },
        success: function (data) {
            console.log(`Lưu câu hỏi ${thuTuCauHoi} thành công vào DB.`);
        },
        error: function (err) {
            guiLoi(err.responseText);
        }
    });
}
function khoaTraLoi() {
    Swal.fire({
        html: 'Không thể chọn đáp án khác khi:<ol><li>1. Đã nộp bài</li><li>2. Hết giờ làm bài</li><li>3. Thoát khỏi bài kiểm tra vượt quá số lần cho phép</li></ol>',
        width: 668,
        showConfirmButton: false,
        toast: true,
        position: 'center',
        timer: 3000,
        timerProgressBar: true,
        background: 'var(--traloisai)',
        color: 'white',
    });
}
function showXacNhanNopBai() {
    Swal.fire({
        title: "Bạn có chắc muốn nộp bài!",
        html: "Hãy đảm bảo rằng tất cả các câu hỏi đã được trả lời!",
        showConfirmButton: true,
        showCancelButton: true,
        confirmButtonText: "Xác nhận",
        cancelButtonText:"Hủy",
        icon: "question",
        customClass: {
            confirmButton: "background-primary",
            cancelButton: "background-danger",
        }
    }).then((result) => {
        if (result.isConfirmed) {
            batdautinhgio = false;
            chamDiem();
            localStorage.clear();
        } else {
            Swal.fire({
                title: "Hủy nộp bài",
                text: "Bạn đã hủy quá trình nộp bài",
                icon:"info",
                showCancelButton: false,
                showConfirmButton:false,
                timer:2000
            })
        }
    })
}
//Hàm dùng để thay đổi nội dung trả lời của học sinh
function changeNoiDungTraLoi(thuTuCauHoi, idChiTietBangDiem, noiDungTraLoi) {
    if (storedDataChiTiet[thuTuCauHoi].Id == idChiTietBangDiem) {
        storedDataChiTiet[thuTuCauHoi].DapAnHocSinhChon = noiDungTraLoi;
        localStorage.setItem(privateKey+'chiTiet', JSON.stringify(storedDataChiTiet));
        luuCauHoi(thuTuCauHoi, idChiTietBangDiem, noiDungTraLoi);//Thông báo lưu câu trả lời
    }
    else
        Swal.fire(`Không tìm thấy chi tiết bảng điểm có mã <span style="color:red">${idChiTietBangDiem}</span>`);
}
function changeNoiDungTraLoi_(quizId, noiDungTraLoi) {
    changeNoiDungTraLoi(thuTuCauHoi, $(`#chiTietBangDiemId_${quizId}`).val(), noiDungTraLoi);
}
function makeLocalStorage(kt, hs) {
    $.ajax({
        url: "LamBaiv2/getDataChiTietBangDiem",
        type: 'GET',
        data: { makykt: kt, idhs: hs },
        beforeSend: function () {
            customPopup('Đang gửi yêu cầu dữ liệu','Xin hãy chờ...');
        },
        success: function (data) {
            // Lưu dữ liệu vào LocalStorage
            localStorage.setItem(privateKey + 'chiTiet', JSON.stringify(data.chiTiets));
            localStorage.setItem(privateKey + 'cauHoi', JSON.stringify(data.cauHois));
            storedDataChiTiet = data.chiTiets;
            storedDataCauHoi = data.cauHois;
            //
            trontraloi = storedDataChiTiet[0].CauHoiId;
            //Xử lý điền tên kỳ kiểm tra
            $.ajax({
                url: "LamBaiv2/writeTenKyKT",
                success: function (ten) {
                    localStorage.setItem('tenKyKT', `<span class="text-gardient">${ten}</span>`);
                    tenKyKT.innerHTML = localStorage.getItem("tenKyKT");
                }
            });
            xuLyDuLieu(() => {
                layThongTinSTT(() =>{
                    phucHoiBaiLam();
                });
                if (storedDataCauHoi[0].NoiDung != null) {
                    guiLoi(storedDataCauHoi[0].NoiDung).then((isconfirmed) => {
                        localStorage.clear();
                        window.location.href = "/dskythi";
                    });
                }
                else guiThanhCong();
            });
        },
        error: function (err) {
            guiLoi(err.responseText);
        }
    });
}
async function xuLyDuLieu(callback) {
    //Gửi yêu cầu xử lý câu hỏi
    await $.ajax({
        url: "LamBaiv2/partNoiDungCauHoi",
        type: "POST",
        //contentType: "application/json; charset=utf-8",
        data: {model:storedDataCauHoi, makykt:kt },
        dataType: "html",
        beforeSend: function () {
            customPopup('Đã nhận được dữ liệu', 'Tiến hành xử lý câu hỏi...');
        },
        success: function (response) {
            $("#slideChiTietCauHoi>.carousel-inner").html(response);
            callback();
        },
        error: function (error) {
            guiLoi(error.responseText);
        },
    });
}
function layThongTinSTT(callback) {
    $.ajax({
        url: "LamBaiv2/partSttCauHoi",
        type: "POST",
        data: { makykt: kt, idhs: hs },
        dataType: "html",
        success: function (response) {
            $("#sttCauHoi > .content").html(response);
            $.each(storedDataChiTiet, (index, chiTiet) => {
                if (index > 0) {
                    //Xử lý cho btnStt
                    if (chiTiet.DapAnHocSinhChon != _chuaTraLoi) $(`#btnSTT${index}`).addClass("traloi");
                }
            });
            callback();
        },
        error: function (error) {
            guiLoi(error.responseText);
        },
    });
}
function phucHoiBaiLam() {
    Swal.update({ showConfirmButton: true });
    $.each(storedDataChiTiet, (index, chiTiet) => {
        if (index > 0) {
            switch (chiTiet.quizType) {
                case quizType.MotLuaChon:
                    motLuaChon(chiTiet);
                    break;
                case quizType.NhieuLuaChon:
                    nhieuLuaChon(chiTiet);
                    break;
                case quizType.GhepNoi:
                    ghepnoi(chiTiet);
                    break;
                case quizType.SapXep:
                    makeSortable();//Khởi tạo sortable
                    sapxep(chiTiet);
                    break;
                case quizType.TuLuan:
                    tuLuan(chiTiet);
                    break;
                case quizType.DragWord:
                    initDragWord(chiTiet.CauHoiId);
                    dragword(chiTiet);
                    break;
                case quizType.TrueFalse:
                    truefalse(chiTiet);
                    break;
                default: break;
            }
        }
    })
}
function truefalse(chiTiet) {
    if (chiTiet.DapAnHocSinhChon == _chuaTraLoi) return;
    var r1, v1;
    [r1, v1] = chiTiet.DapAnHocSinhChon.split('╥');

    var p1 = r1.split('ß').map((r, i) => { return { text: r, value: v1.split('ß')[i] }; });

    p1.forEach((v, i) => {
        $(`select[quizId='${chiTiet.CauHoiId}'][data-traloi='${v.text}']`).val(v.value);
    })
}
function tuLuan(chiTiet) {
    if (chiTiet.DapAnHocSinhChon == _chuaTraLoi) return;
    var ct = JSON.parse(chiTiet.DapAnHocSinhChon);
    
    if (ct.fileName == "Link") {
        document.getElementById(`tuluan-link-input-${chiTiet.CauHoiId}`).value = ct.fileId;
        oldLink = ct.fileId;
    }
    else if (ct.fileName == "shortAnswer") {
        document.getElementById(`tuluan-shortAnswer-input-${chiTiet.CauHoiId}`).value = ct.fileId;
        oldValue = ct.fileId;
    }
    else{
        setInfoWithId(chiTiet.Id, ct);
    }
}
function setInfoWithId(cTId, data) {
    const name = document.getElementById("lblFileName" + cTId);
    const size = document.getElementById("lblFileSize" + cTId);
    const time = document.getElementById("lblTimeUpload" + cTId);
    const originname = document.getElementById("lblOriginFileName" + cTId);
    const previewLink = document.getElementById("lblPreview" + cTId);
    name.innerHTML = data.fileName;
    size.innerHTML = GetContentLengthString(data.fileSize);
    time.innerHTML = data.timeUpload;
    originname.innerHTML = data.originalFileName;
    previewLink.innerHTML = `<a href="${previewLink}" target="_blank">Xem</a>`;
}
function motLuaChon(chiTiet) {
    var elementTraLoi = $(`#TraLoiCuaHocSinh_${chiTiet.CauHoiId}`);
    elementTraLoi.val(chiTiet.DapAnHocSinhChon);
    var allOptions = $(`input[type='radio'][name='luachon-${chiTiet.CauHoiId}']`);
    setPreChecked_MotLuaChon(null, allOptions, chiTiet.DapAnHocSinhChon);
}
function nhieuLuaChon(chiTiet) {
    var elementTraLoi = $(`#TraLoiCuaHocSinh_${chiTiet.CauHoiId}`);
    elementTraLoi.val(chiTiet.DapAnHocSinhChon);
    var allOptions = $(`input[type='checkbox'][name='luachon-${chiTiet.CauHoiId}']`);
    setPreChecked_NhieuLuaChon(allOptions, chiTiet.DapAnHocSinhChon);
}
function sapxep(chiTiet) {
    var elementTraLoi = $(`#TraLoiCuaHocSinh_${chiTiet.CauHoiId}`);
    elementTraLoi.val(chiTiet.DapAnHocSinhChon);
    var allOptions = $(`div[name='luachon-${chiTiet.CauHoiId}'] span`);
    setPreSort_SapXep(allOptions, chiTiet.DapAnHocSinhChon);
}
function dragword(chiTiet) {
    var elementTraLoi = $(`#TraLoiCuaHocSinh_${chiTiet.CauHoiId}`);
    elementTraLoi.val(chiTiet.DapAnHocSinhChon);
    var allSelects = $(`select[name='select-dragword-${chiTiet.CauHoiId}']`);
    var allDraggableWords = $(`div[name='luachon-${chiTiet.CauHoiId}']`);
    setPreDragWord(allSelects, chiTiet.DapAnHocSinhChon, chiTiet.CauHoiId);
    //setPreDragWord(allSelects, allDraggableWords, chiTiet.DapAnHocSinhChon, chiTiet.CauHoiId);
}
function ghepnoi(chiTiet) {
    var elementTraLoi = $(`#TraLoiCuaHocSinh_${chiTiet.CauHoiId}`);
    elementTraLoi.val(chiTiet.DapAnHocSinhChon);
    var allopts = $(`div [id^='dapAn-cot-b_${chiTiet.CauHoiId}_dong_']`);
    setPreGhepNoi(allopts, chiTiet.DapAnHocSinhChon, chiTiet.CauHoiId);
}
function phongtohinh(picPath) {
    Swal.fire({
        imageUrl: `${picPath}`,
        imageWidth: '100%',
        imageHeight: '100%',
        imageAlt: 'Custom image',
    })
}
//#region Xử lý carousel change (thay đổi slide) - thay đổi ActiveQuizType)
$('#slideChiTietCauHoi').on('slid.bs.carousel', function () {
    var activeItem = $('.carousel-inner .carousel-item.active');
    activeQuizType = parseInt(activeItem[0].dataset.quiztype);
    if (activeQuizType == 5) tinhValid = false; else tinhValid = true;
});
//#endregion
function slideChange() {

}
function Encrypt(str) {
    if (!str) str = "";
    str = (str == "undefined" || str == "null") ? "" : str;
    try {
        var key = 146;
        var pos = 0;
        ostr = '';
        while (pos < str.length) {
            ostr = ostr + String.fromCharCode(str.charCodeAt(pos) ^ key);
            pos += 1;
        }

        return ostr;
    } catch (ex) {
        return '';
    }
}
function Decrypt(str) {
    if (!str) str = "";
    str = (str == "undefined" || str == "null") ? "" : str;
    try {
        var key = 146;
        var pos = 0;
        ostr = '';
        while (pos < str.length) {
            ostr = ostr + String.fromCharCode(key ^ str.charCodeAt(pos));
            pos += 1;
        }
        return ostr;
    } catch (ex) {
        return '';
    }
}
function getTronTraLoi(maKyKT) {
    return $.ajax({
        url: "LamBaiv2/getTronTraLoi",
        type: "GET",
        data: { makykt: maKyKT },
        success: function(data){
            return data;
        },
        error: guiLoi("Không lấy được thông tin kỳ kiểm tra"),
    })
}
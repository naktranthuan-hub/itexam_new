function khoaTraLoi() {
    Swal.fire({
        html: 'Không thể chọn đáp án khác khi đã nộp bài hoặc hết giờ làm bài',
        width: 668,
        showConfirmButton: false,
        toast: true,
        position: 'center',
        timer: 2000,
        background: 'var(--traloisai)',
        color: 'white',
    });
}
function showXacNhanNopBai_without_dudoan() {
    Swal.fire({
        title: "Bạn có chắc muốn nộp bài!",
        html: "Hãy đảm bảo rằng tất cả các câu hỏi đã được trả lời!",
        showConfirmButton: true,
        showCancelButton: true,
        confirmButtonText: "Xác nhận",
        cancelButtonText: "Hủy",
        icon: "question",
        customClass: {
            confirmButton: "background-primary",
            cancelButton: "background-danger",
        }
    }).then((result) => {
        if (result.isConfirmed) {
            batdautinhgio = false;
            duDoan = -1;
            chamDiem();
            localStorage.clear();
        } else {
            Swal.fire({
                title: "Hủy nộp bài",
                text: "Bạn đã hủy quá trình nộp bài",
                icon: "info",
                showCancelButton: false,
                showConfirmButton: false,
                timer: 2000
            })
        }
    })
}
function showXacNhanNopBai() {
    Swal.fire({
        title: "Bạn có chắc muốn nộp bài!",
        html: "Hãy đảm bảo rằng tất cả các câu hỏi đã được trả lời!",
        showConfirmButton: true,
        showCancelButton: true,
        confirmButtonText: "Xác nhận",
        cancelButtonText: "Hủy",
        icon: "question",
        customClass: {
            confirmButton: "background-primary",
            cancelButton: "background-danger",
        }
    }).then((result) => {
        if (result.isConfirmed) {
            Swal.fire({
                title: "Dự đoán số người làm bài",
                input: "text",
                inputAttributes: {
                    autocapitalize: "off"
                },
                showCancelButton: true,
                confirmButtonText: "Gửi bài",
            }).then((res) => {
                if (res.isConfirmed) {
                    batdautinhgio = false;
                    duDoan = res.value;
                    chamDiem();
                    localStorage.clear();
                }
                else {
                    Swal.fire({
                        title: "Hủy nộp bài",
                        text: "Bạn đã hủy quá trình nộp bài",
                        icon: "info",
                        showCancelButton: false,
                        showConfirmButton: false,
                        timer: 2000
                    })
                }
            })
        } else {
            Swal.fire({
                title: "Hủy nộp bài",
                text: "Bạn đã hủy quá trình nộp bài",
                icon: "info",
                showCancelButton: false,
                showConfirmButton: false,
                timer: 2000
            })
        }
    })
}
//Hàm dùng để thay đổi nội dung trả lời của học sinh
function changeNoiDungTraLoi(thuTuCauHoi, idChiTietBangDiem, noiDungTraLoi) {
    if (storedDataChiTiet[thuTuCauHoi].IdChiTiet == idChiTietBangDiem) {
        storedDataChiTiet[thuTuCauHoi].LuaChon = noiDungTraLoi;
        localStorage.setItem(privateKey + 'chiTiet', JSON.stringify(storedDataChiTiet));
        luuCauHoi(thuTuCauHoi);
    }
    else
        Swal.fire(`Không tìm thấy chi tiết bảng điểm có mã <span style="color:red">${idChiTietBangDiem}</span>`);
}
function changeNoiDungTraLoi_(quizId, noiDungTraLoi) {
    changeNoiDungTraLoi(thuTuCauHoi, $(`#chiTietBangDiemId_${quizId}`).val(), noiDungTraLoi);
}
function luuCauHoi(thuTuCauHoi) {
    Swal.fire({
        html: `<span style="color:white">Câu hỏi <b>\"${thuTuCauHoi+1}\"</b> đã được lưu!</span>`,
        icon: 'success',
        width: 400,
        showConfirmButton: false,
        toast: true,
        position: 'bottom-start',
        timer: 1000,
        background: '#03a4ed',
    });
}
function chamDiem() {
    $.ajax({
        url: 'BaiLam/ChamDiem',
        type: "POST",
        dataType: 'json',
        data: { tongSoDuDoan: duDoan, chiTietBangDiems: storedDataChiTiet },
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
            Swal.fire({
                html: `<div class="purples">Congratulations</br><span class="diem mint">${data.diem}/30 points</span><span class="thoigian">${data.thoigian}</span></div>`,
                showCancelButton: false,
                showConfirmButton: false,
                allowOutsideClick: true,
                backdrop: true,
                customClass: {
                    confirmButton: "background-primary",
                    cancelButton: "background-danger",
                    popup: "hienthidiem",
                }
            }).then(() => {
                allowLamBai = false;
                batdautinhgio = false;
                $("#btnNopBai").addClass("disabled");
                window.location.href = "../HLHPN/DaLamBai";
            });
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
        backdrop: true,
        customClass: {
            confirmButton: "background-primary",
            cancelButton: "background-danger",
            popup: "hienthidiem",
        }
    });
}
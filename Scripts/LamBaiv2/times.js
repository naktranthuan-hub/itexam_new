//Xử lý thời gian=========================================================
var thoiGianCapNhat = 1;
function tinhthoigian() {
    if (batdautinhgio == false) return;
    var phut = $("#phut");
    var giay = $("#giay");
    var phut_pr = $("#phut-pr");
    var giay_pr = $("#giay-pr");
    thoigianconlai = thoigianconlai - 1;
    phut.html(format(parseInt(thoigianconlai / 60)));
    giay.html(format(thoigianconlai % 60));

    phut_pr.html(format(parseInt(thoigianconlai / 60)));
    giay_pr.html(format(thoigianconlai % 60));
    if (thoigianconlai <= 0) {
        thoigianconlai = 0;
        hetthoigian(false);
        giay.html("00");
        giay_pr.html("00");
    }
    if (thoigianconlai % thoiGianCapNhat == 0 && thoigianconlai > 0) {
        capnhatthoigianhetgio(thoigianconlai);//Cập nhật thời gian mỗi 10 giây 1 lần
    }
}
function hetthoigian(nopbai = false) {
    var btns = $("#navCauHoi").find("button");
    Array.from(btns).forEach(function (s) {
        $(s).addClass("disabled");
        $(s).removeClass("btn-default");
    });
    //Khóa toàn bộ các button Lưu dữ liệu của câu hỏi tự luận*@
    var btnLuuDuLieu = document.getElementsByClassName("luudulieu");
    Array.from(btnLuuDuLieu).forEach(function (s) {
        $(s).attr("disabled", "disabled");
        $(s).addClass("disabled");
    });//Kết thúc
    capnhatthoigianhetgio(0);//Chạy lần cuối cùng để đảm bảo thời gian đã về 0
    clearInterval(interval); //Kết thúc tính thời gian
    //clearInterval(interval2);//Kết thúc cập nhật thời gian lên hệ thống
    if (nopbai == false) {
        Swal.fire({
            title: 'Đã hết thời gian làm bài',
            icon: 'warning',
            showConfirmButton: true,
            timer: 3000,
            timerProgressBar: true,
            confirmButtonText: 'Đóng',
            allowOutsideClick:false,
            customClass: {
                confirmButton:'background-primary'
            }
        });
        disableDragWord();
        allow_lambai = false;
    }
}
function capnhatthoigianhetgio(sec) {
    //$.ajax({
    //    method: "POST",
    //    url: "LamBai/CapNhatThoiGianLamBai",
    //    data: { tgconlai: sec, mabangdiem: mabd },
    //})
    localStorage.setItem(hs + mabd, sec);
}
var interval = setInterval(tinhthoigian, 1000);
//kết thúc xử lý thời gian=====================================================
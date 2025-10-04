var solan = 0,solanToiDa=5;
var tinhValid = false;
$(function () {
    console.log("số lần: "+localStorage.getItem("solan"));
    if (localStorage.getItem("solan") == null) {
        localStorage.setItem("solan", 0);
    }
    else {
        solan = parseInt(localStorage.getItem("solan"));
    }
    if (solan >= solanToiDa && tinhValid==true) {
        allow_lambai = false;
        thongbaoSoLan();
    }
});
document.addEventListener('visibilitychange', function () {
    if (document.visibilityState == 'hidden' && tinhValid == true) {
        solan += 1;
        if (solan <= solanToiDa + 1)
            localStorage.setItem("solan", solan);
    }
    else {
        if (localStorage.getItem("solan") != null && tinhValid == true) {
            batdautinhgio = false;
            thongbaoSoLan();
        }
    }

});
//window.addEventListener('blur', function () {
//    solan += 1;
//    if (solan <= solanToiDa+1)
//        localStorage.setItem("solan", solan);
//});

//window.addEventListener('focus', function () {
//    if (localStorage.getItem("solan") != null && tinhValid == true) {
//        batdautinhgio = false;
//        thongbaoSoLan();
//    }
//});
function thongbaoSoLan() {
    if (allow_lambai == false) { return; }
    Swal.fire({
        title: 'Nhắc nhở',
        html: `Bạn đã thoát khỏi bài kiểm tra <b>${solan}</b> lần<br/>Khi vượt quá <b>${solanToiDa}</b> lần bạn bắt buộc phải nộp bài`,
        icon: 'warning',
        allowOutsideClick: false,
        confirmButtonText: 'Xác nhận',
    }).then(() => {
        batdautinhgio = true;
        if (solan >= solanToiDa+1) {
            batdautinhgio = false;
            allow_lambai = false;
            Swal.fire({
                title: '<span style="color:#08f5ad">Nhắc nhở</span>',
                html: '<span style="color:white">Bạn đã thoát khỏi bài kiểm tra quá số lần cho phép<br/>Bắt buộc phải nộp bài!</span>',
                background: "#f00",
                confirmButtonText: "Xác nhận",
            });
        }
    });
}
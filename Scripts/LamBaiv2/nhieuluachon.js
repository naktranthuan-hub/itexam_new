function nhieuLuaChonChange(e) {
    var el = $(e);
    var name = '';
    name = el.attr("name");
    quizId = el.attr("quizId");
    var elementTraLoi = $(`#TraLoiCuaHocSinh_${quizId}`);
    var khoaDoiTraLoi = (thoigianconlai <= 0 || !allow_lambai);
    var dapAnDaChon = elementTraLoi.val();
    var allOptions = $(`input[type='checkbox'][name='luachon-${quizId}']`);
    if (khoaDoiTraLoi == true) {
        if (!dapAnDaChon.split('╥').includes(el.val()))
            el.prop("checked", false);
        else
            el.prop("checked", true);
        khoaTraLoi();//Gọi thông báo khóa trả lời
    }
    else {
        if (el.prop("checked") == false) {//bỏ chọn
            el.parent().removeClass("checked");
            dapAnDaChon = "╥" + dapAnDaChon;//Cộng thêm vô để chuẩn hóa lại cho dễ xóa
            dapAnDaChon = dapAnDaChon.replace("╥" + el.val(), "").replace("╥", "");
        }
        else {//chọn
            el.parent().addClass("checked");
            if (dapAnDaChon == _chuaTraLoi) dapAnDaChon = "";
            dapAnDaChon = dapAnDaChon + "╥" + el.val();
        }
        elementTraLoi.val(dapAnDaChon);

        if (haveChecked(allOptions))
            btn.addClass("traloi");
        else {
            btn.removeClass("traloi");
            btn.focus();
            elementTraLoi.val(_chuaTraLoi);
        }
        //Thay đổi nội dung trong localStorage
        changeNoiDungTraLoi(thuTuCauHoi, $(`#chiTietBangDiemId_${quizId}`).val(), elementTraLoi.val());
    }
}
function haveChecked(allOp) {
    var allUncheck = true;
    $.each(allOp, (index, element) => {
        if (element.checked) allUncheck = false;
    });
    return !allUncheck;
}
function setPreChecked_NhieuLuaChon(allopts, lastChecked_val) {
    $.each(allopts, (index, element) => {
        var el = $(element);
        if (lastChecked_val.split("╥").includes(el.val())) {
            el.prop("checked", true);
            el.parent().addClass("checked")
        }
        else
            el.prop("checked", false);
    });
}
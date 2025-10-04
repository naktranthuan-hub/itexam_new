class NhieuLuaChon {
    constructor() { }
    onChange(e) {
        var el = $(e);
        var name = '',quizId='';
        name = el.attr("name");
        quizId = el.attr("quizid");
        var elementTraLoi = $(`#TraLoiCuaHocSinh_${quizId}`);
        var khoaDoiTraLoi = baiLam.khoaTraLoi;
        var dapAnDaChon = elementTraLoi.val();
        var allOptions = $(`input[type='checkbox'][name='luachon-${quizId}']`);
        if (khoaDoiTraLoi == true) {
            if (!dapAnDaChon.split('╥').includes(el.val()))
                el.prop("checked", false);
            else
                el.prop("checked", true);
            thongBao.khoaTraLoi();//Gọi thông báo khóa trả lời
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

            if (this.#haveChecked(allOptions))
                btn.addClass("traloi");
            else {
                btn.removeClass("traloi");
                btn.focus();
                elementTraLoi.val(_chuaTraLoi);
            }
            baiLam.luuTraLoi($(`#chiTietBangDiemId_${quizId}`).val(), elementTraLoi.val());
        }
    }
    #haveChecked(allOp) {
        var allUncheck = true;
        $.each(allOp, (index, element) => {
            if (element.checked) allUncheck = false;
        });
        return !allUncheck;
    }
    #setPreChecked_NhieuLuaChon(allopts, lastChecked_val) {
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
}
/**
 * @type {NhieuLuaChon}
 */
const nhieuLuaChon = new NhieuLuaChon();
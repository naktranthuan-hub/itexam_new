//Mỗi khi thay đổi giá trị của Radio option thì thêm hoặc bỏ class checked
class MotLuaChon{
    constructor() { }
    onChange(e) {
        var el = $(e);
        var name = '',quizId='';
        name = el.attr("name");
        quizId = el.attr("quizId");
        var elementTraLoi = $(`#TraLoiCuaHocSinh_${quizId}`);
        var khoaDoiTraLoi = baiLam.khoaTraLoi;
        var dapAnDaChon = elementTraLoi.val();

        var allOptions = $(`input[type='radio'][name='${name}']`);
        if (khoaDoiTraLoi == true) {
            //Khi trả lời đã khóa sẽ có trường hợp học sinh không trả lời
            //đồng nghĩa với $("#TraLoiCuaHocSinh_@Model.Id").val()) là null
            //thì không cho gán câu trả lời
            this.#removeAllChecked(allOptions);
            this.#setPreChecked_MotLuaChon(el, allOptions, dapAnDaChon);
            thongBao.khoaTraLoi();//Gọi thông báo khóa trả lời
            return false;
        }
        else {
            this.#removeAllChecked(allOptions);
            //Thêm màu sắc cho div form-check
            //phần bao lấy cái el (lựa chọn)

            el.parent().addClass("checked");
            elementTraLoi.val(el.val());
            if (elementTraLoi.val() != _chuaTraLoi)
                btn.addClass("traloi");
            //Lưu trữ đáp án học sinh chọn
            baiLam.luuTraLoi($(`#chiTietBangDiemId_${quizId}`).val(), elementTraLoi.val())
        }
    }
    /** 
     * Xóa toàn bộ class checked cho các lựa chọn
     * @param {HTMLCollection} allopts ví dụ $(`input[type='radio'][name='${name}']`);
     */
    #removeAllChecked(allopts) {
        Array.from(allopts).forEach(function (e) {
            e.parentElement.classList.remove("checked");
        })
    }
    #setPreChecked_MotLuaChon(currentEle, allopts, lastChecked_val) {
        if (lastChecked_val == "" && currentEle != null) {
            currentEle.prop("checked", false);//Không cho chọn câu trả lời
        }

        Array.from(allopts).forEach(function (e) {
            //lặp qua từng input element và kiểm tra
            //nếu như element hiện tại có giá trị bằng với giá trị đã chọn trước đó
            //thì gắn lại Class checked và gán property cũng là check luôn
            if (e.value == lastChecked_val) {
                $(e.parentElement).addClass("checked")
                $(e).prop("checked", true)
            }
        });
    }

}
/**@type {MotLuaChon}*/
const motLuaChon = new MotLuaChon();
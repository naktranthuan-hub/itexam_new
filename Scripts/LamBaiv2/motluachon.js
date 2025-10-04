//Mỗi khi thay đổi giá trị của Radio option thì thêm hoặc bỏ class checked
function radioChange(e) {
//}
//$("input[type='radio']").change(function() {
    var el = $(e);
    var name = '';
    name = el.attr("name");
    quizId = el.attr("quizId");
    var elementTraLoi = $(`#TraLoiCuaHocSinh_${quizId}`);
    var khoaDoiTraLoi = (thoigianconlai <= 0 || !allow_lambai);
    var dapAnDaChon = elementTraLoi.val();
    
    var allOptions = $(`input[type='radio'][name='${name}']`);
    if (khoaDoiTraLoi == true) {
            //Khi trả lời đã khóa sẽ có trường hợp học sinh không trả lời
            //đồng nghĩa với $("#TraLoiCuaHocSinh_@Model.Id").val()) là null
            //thì không cho gán câu trả lời
        removeAllChecked(allOptions);
        setPreChecked_MotLuaChon(el, allOptions, dapAnDaChon);
        khoaTraLoi();//Gọi thông báo khóa trả lời
        return false;
    }
    else {
        removeAllChecked(allOptions);
     //Thêm màu sắc cho div form-check
     //phần bao lấy cái el (lựa chọn)
   
        el.parent().addClass("checked");
        elementTraLoi.val(el.val());
        if (elementTraLoi.val() != _chuaTraLoi)
            btn.addClass("traloi");
        //Thay đổi nội dung trong localStorage
        changeNoiDungTraLoi(thuTuCauHoi, $(`#chiTietBangDiemId_${quizId}`).val(), elementTraLoi.val());
    }
}
//Xóa toàn bộ class checked cho các lựa chọn
function removeAllChecked(allopts) {
    Array.from(allopts).forEach(function (e) {
        e.parentElement.classList.remove("checked");
    })
}
//Gán lại lựa chọn đã chọn trước đó
function setPreChecked_MotLuaChon(currentEle, allopts, lastChecked_val) {
    if (lastChecked_val == "" && currentEle !=null) {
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
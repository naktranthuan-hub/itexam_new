var tempDapAns = {};
// Hàm để khởi tạo tempDapAn cho một chiTietBangDiemId cụ thể
function initTempDapAn(chiTietBangDiemId, soluongDapAn) {
    if (!tempDapAns[chiTietBangDiemId]) {
        const traLoiArray = Array.from({ length: soluongDapAn }, (_, index) => `TraLoi${index + 1}`);
        tempDapAns[chiTietBangDiemId] = {
            chiTietBangDiemId: chiTietBangDiemId,
            dapAn: new Array(soluongDapAn).fill(-1),
            traLoi: traLoiArray,
            oldvalue: "-1"
        };
    }
}
function onFocus(select) {
    tempDapAns[$(select).data("chitietid")].oldvalue = $(select).val();
}

function onSelectChange(select) {
    let chiTietBangDiemId = select.dataset.chitietid;
    let indexTraLoi = select.dataset.indextraloi;
    let TraLoi = select.dataset.traloi;
    let selectedValue = $(select).val();
    let oldValue = tempDapAns[chiTietBangDiemId].oldvalue;

    var khoaDoiTraLoi = (thoigianconlai <= 0 || !allow_lambai);
    if (khoaDoiTraLoi) {
        khoaTraLoi();
        selectedValue = oldValue;
        select.value = oldValue;
    } else {
        tempDapAns[chiTietBangDiemId].dapAn[parseInt(indexTraLoi) - 1] = selectedValue;
        tempDapAns[chiTietBangDiemId].traLoi[parseInt(indexTraLoi) - 1] = TraLoi;
        LuuDapAn(chiTietBangDiemId, tempDapAns[chiTietBangDiemId]);
    }
    console.log(tempDapAns);
}
function LuuDapAn(chiTietId, tempdapAn) {
    var daxong = true;
    if (tempDapAns[chiTietId]) {
        $.each(tempdapAn.dapAn, (index, value) => {
            if (value == -1 || value == "-1") {
                daxong = false;
                return false;
            }
        })
        let strResult = tempdapAn.traLoi.join('ß') + '╥' + tempdapAn.dapAn.join('ß');
        if (daxong) {
            changeNoiDungTraLoi(thuTuCauHoi, chiTietId, strResult);
            btn.addClass("traloi");
        }
        else {
            changeNoiDungTraLoi(thuTuCauHoi, chiTietId, strResult);
            btn.removeClass("traloi");
        }
    }
}
function disableSelect() {
    for (var key in tempDapAns) {
        $(`#truefalse-${key} select`).each(function (index, element) {
            element.disabled = true;
        });
    }
    
}
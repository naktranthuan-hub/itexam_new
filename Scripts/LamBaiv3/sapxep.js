/**
 * Lớp dành cho câu hỏi dạng sắp xếp
 */
class SapXep {
    #sapXep_object = [];
    
    constructor() {
    }
    /**
     * @param {lstElementSortable} -Danh sách các element sắp xếp
     */
    set lstElementSortable(lstElementSortable) {
        this.#sapXep_object = lstElementSortable;
    }
    /**
     * Hàm hỗ trợ cho việc sắp xếp bằng cách click chọn element thứ nhất và element thứ hai
     * 1. Chọn element đầu tiên
     * 2. Chọn element cần đổi
     */
    onClick_sapXep(e) {
        if (baiLam.khoaTraLoi) {
            thongBao.khoaTraLoi();
            return false;
        }
        var indx = this.#sapXep_object.findIndex(obj => obj.quizId == e.dataset.quizid);
        if (indx === -1) {
            this.#sapXep_object.push({ quizId: e.dataset.quizid, dapAn1: e.innerText, eleDapAn1: e, dapAn2: "", eleDapAn2: "" });
            e.classList.add("focus");
        } else {
            var ob = this.#sapXep_object[indx];
            ob.dapAn2 = e.innerText;
            ob.eleDapAn2 = e;
            ob.eleDapAn2.innerText = ob.dapAn1;
            ob.eleDapAn1.innerText = ob.dapAn2;
            ob.eleDapAn1.classList.remove("focus");
            if (ob.eleDapAn1 !== ob.eleDapAn2)
                this.GanTraLoiChoSapXep(e);
            this.#sapXep_object.splice(indx, 1);
        }
    }
    phucHoi(allopts, lastValues) {
        if (lastValues != _chuaTraLoi) {
            $.each(lastValues.split('ß'), function (index, value) {
                allopts[index].innerText = value;
            });
        }
    }
    GanTraLoiChoSapXep(e) {
        var quizId;
        var targetId;
        if (e.target) {
            quizId = $("#" + e.target.id).data("quizid");
            targetId = e.target.id;
        }
        else {
            quizId = e.dataset.quizid;
            targetId = `draggablePanelList_${quizId}`;
        }
        var elementTraLoi = $(`#TraLoiCuaHocSinh_${quizId}`);
        var elementChiTietBangDiem = $(`#chiTietBangDiemId_${quizId}`);
        var answer = $('.panel', "#" + targetId).map(function (index, elem) {
            var $listItem = $(elem);
            //newIndex = $listItem.index();
            return $listItem.text().trim();
        }).toArray().join('ß');
        elementTraLoi.val(answer);
        if (btn != undefined)
            btn.addClass("traloi");
        baiLam.luuTraLoi(elementChiTietBangDiem.val(), answer);
    }
    initSortable() {
        const self = this;
        //Make all panelList sortable
        var panelList = $('#sortable .draggable');
        var khoaDoiTraLoi;

        if (panelList.length > 0) {
            panelList.sortable({
                handle: '.panel-heading',
                cancel: '.sort-disabled',
                placeholder: 'ui-state-highlight',
                start: function (event, ui) {
                    khoaDoiTraLoi = baiLam.khoaTraLoi;
                    if (khoaDoiTraLoi) {
                        thongBao.khoaTraLoi();
                    }
                },
                stop: function () {
                    if (khoaDoiTraLoi)
                        panelList.sortable("cancel");
                },
                update: function (e) {
                    if (!khoaDoiTraLoi)
                        self.GanTraLoiChoSapXep(e);
                }
            });
        }
    }
}

const sapXep = new SapXep();
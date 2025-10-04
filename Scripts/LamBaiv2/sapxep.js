function makeSortable() {
    //Make all panelList sortable
    var panelList = $('#sortable .draggable');
    var khoaDoiTraLoi;
    if (panelList.length > 0) {
        panelList.sortable({
            handle: '.panel-heading',
            cancel: '.sort-disabled',
            placeholder: 'ui-state-highlight',
            start: function (event, ui) {
                khoaDoiTraLoi = (thoigianconlai <= 0 || !allow_lambai);
                if (khoaDoiTraLoi) {
                    khoaTraLoi();
                }
            },
            stop: function () {
                if (khoaDoiTraLoi)
                    panelList.sortable("cancel");
            },
            update: function (e) {
                if(!khoaDoiTraLoi)
                GanTraLoiChoSapXep(e);
            }
        });
    }
}
function GanTraLoiChoSapXep(e) {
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
    var answer = $('.panel', "#"+targetId).map(function (index, elem) {
        var $listItem = $(elem);
        //newIndex = $listItem.index();
        return $listItem.text().trim();
    }).toArray().join('ß');
    elementTraLoi.val(answer);
    if (btn != undefined)
        btn.addClass("traloi");
    changeNoiDungTraLoi_(quizId, answer);
}
function setPreSort_SapXep(allopts, lastValues) {
    if (lastValues != _chuaTraLoi) {
        $.each(lastValues.split('ß'), function (index, value) {
            allopts[index].innerText = value;
        });
    }
}
var sapXep_object = [];
function onClick_sapXep(e) {
    if (!allow_lambai) {
        khoaTraLoi();
        return false;
    }
    var indx = sapXep_object.findIndex(obj => obj.quizId == e.dataset.quizid);
    if (indx === -1) {
        sapXep_object.push({ quizId: e.dataset.quizid, dapAn1: e.innerText, eleDapAn1: e, dapAn2: "", eleDapAn2: "" });
        e.classList.add("focus");
    } else {
        var ob = sapXep_object[indx];
        ob.dapAn2 = e.innerText;
        ob.eleDapAn2 = e;
        ob.eleDapAn2.innerText = ob.dapAn1;
        ob.eleDapAn1.innerText = ob.dapAn2;
        ob.eleDapAn1.classList.remove("focus");
        if(ob.eleDapAn1!==ob.eleDapAn2)
            GanTraLoiChoSapXep(e);
        sapXep_object.splice(indx, 1);
    }
}
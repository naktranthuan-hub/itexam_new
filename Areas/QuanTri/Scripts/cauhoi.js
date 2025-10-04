var _khoi = "";
var _DapAn = [1,1,1,1,1,1,1,1];
var _editColumns = ["NoiDung", "quizType", "Lop"];
var _quizTypeLookup = [
    { value: 1, text: 'Một lựa chọn' },
    { value: 2, text: 'Nhiều lựa chọn' },
    { value: 3, text: 'Ghép nối' },
    { value: 4, text: 'Sắp xếp' },
    { value: 5, text: 'Tự luận' },
    { value: 6, text: 'Điền khuyết' },
    { value: 7, text: 'Đúng sai' }
];
var _quizType = {
    MotLuaChon: 1,
    NhieuLuaChon: 2,
    GhepNoi: 3,
    SapXep: 4,
    TuLuan: 5,
    DragWord: 6,
    TrueFalse: 7
};

//#region Những sự kiện mới được viết thêm hoặc thay thế
function grid_Cell_dbClick(e) {
    var colName = e.column.dataField;
    if (e.rowType == "data" && e.rowIndex >= 1 && (colName == "ChuDe" || colName == "BaiSo" || colName == "MaKyKTs")) {
        e.component.option("editing.mode", "batch");
        e.component.option("editing.startEditAction", "click");
        e.component.editCell(e.rowIndex, colName);
    }
}
function onClick_Edit(e) {
    e.component.editRow(e.row.rowIndex);
}
function onClick_Delete(e) {
    e.component.deleteRow(e.row.rowIndex);
}
function onClick_Save(e) {
    var dg = getDataGridInstance();
    dg.saveEditData();
    dg.option("editing.mode", "popup");
    Array.from(dg.getVisibleColumns()).forEach((col, index) => {
        if ($.inArray(col.dataField, _editColumns)) {
            col.allowEditing = false;
        }
    });
}
function onBtnOnTextBoxClick(e) {
    const button = e.component;
    const value = button.option("value");
    const indexDapAn = parseInt(button.option("name").slice(-1))-1;
    if (value == 1) {
        button.option("text", "Sai");
        button.option("value", 0);
        button.option("icon", "remove");
        button.option("type", "danger");
        _DapAn[indexDapAn] = 0;
    }
    else if (value == 0) {
        button.option("text", "Đúng");
        button.option("value", 1);
        button.option("icon", "check");
        button.option("type", "success");
        _DapAn[indexDapAn] = 1;
    }
}
function onBtnGroupClick(e) {
    if (e.itemData.hint == "Lưu dữ liệu") {
        getDGI().saveEditData();
    }
    else if (e.itemData.hint == "Đóng") {
        getDGI().cancelEditData();
    }
    else {
        showHuongDan();
    }
}
function showHuongDan() {
    Swal.fire({
        title: '<red>Những lưu ý</red>',
        html: "<div style=\"text-align:justify\"><ul>" +
            "<li>Loại câu hỏi <b>một lựa chọn, sắp xếp, kéo thả, tự luận</b> chỉ lấy đáp án đầu tiên từ.</li>" +
            "<li>Loại câu hỏi <b>điền khuyết</b> bắt buộc đặt những kết quả theo đúng vị trí.</li>" +
            "<li>Loại câu hỏi đúng sai cần xác định Đúng/Sai khi đưa ra nhận định" +
            "</ul></div>",
        showCloseButton: false,
        showCancelButton: false,
        showConfirmButton: false,
        focusConfirm: false,
        confirmButtonText: 'Đóng'
    })
}
//#endregion
function onClick_UpdateImg(e) {
    var cauHoiID = e.row.key;
    //Bước 1. Lấy thông tin của câu hỏi từ ajax
    //Bước 2. Chuyển thông tin vào modal
    //Bước 3. Hiển thị modal. Mọi thứ trong modal đã xử lý hết rồi nên chỉ cần hiển thị modal là được
    $.ajax({
        url: "QTCauHoi/GetImgSrc",
        data: { id: cauHoiID },
        success: function (data) {
            var i = { "src": "/Images_Store/" + data, "dataset": { "idcauhoi": cauHoiID } };
            phongtohinh(i);
        },
        error: function (er) {
            console.log(er);
        }
    })
}
var sle_QuizType = 0;
var dapAn = "";
var maxItems = 0;
var modal = document.getElementById("imgZoom");

/// <summary>
/// Lấy instance của DataGrid
/// </summary>
function getDataGridInstance() {
    return $("#dxGridCauHoi").dxDataGrid("instance");
}

/// <summary>
/// Lấy instance của DataGrid
/// </summary>
function getDGI() {
    return getDataGridInstance();
}
function getTagBoxInstance(id) {
    return $(`#${id}`).dxTagBox("instance");
}
function getTextBoxInstance(id) {
    return $(`#${id}`).dxTextBox("instance");
}
function cellTemplate(container, options) {
    var noBreakSpace = "\u00A0",
        text = (options.value || []).map(element => {
            return options.column.lookup.calculateCellValue(element);
        }).join(", ");
    container.text(text || noBreakSpace).attr("title", text);
}
function calculateFilterExpression(filterValue, selectedFilterOperation, target) {
    if (target === "search" && typeof (filterValue) === "string") {
        return [this.dataField, "contains", filterValue]
    }
    return function (data) {
        //console.log('ab');
        return (data.MaKyKTs || []).indexOf(filterValue) !== -1
    }
}
//#region Khu vực xử lý các sự kiện trong FORM
function onValidating(e) {
    //Xử lý bỏ qua valid

    if (sle_QuizType == _quizType.TuLuan) {
        e.newData.TraLoi1 = "TraLoi1";
        e.newData.TraLoi2 = "TraLoi2";
        e.newData.TraLoi3 = "TraLoi3";
        e.newData.TraLoi4 = "TraLoi4";
        $.each(e.brokenRules, function (i, obj) {
            if (obj && (obj['message'].includes("Trả lời 1") || obj['message'].includes("Trả lời 2")
                || obj['message'].includes("Trả lời 3") || obj['message'].includes("Trả lời 4"))) {
                obj.isValid = true;
            }
        });
        e['isValid'] = true;
    }
    else if (sle_QuizType == _quizType.TrueFalse) {
        if (e.newData.DapAn[0] == "TraLoi1ßTraLoi2ßTraLoi3") {
            e.newData.TraLoi4 = "@@";
        }
        $.each(e.brokenRules, function (i, obj) {
            if (obj && (obj['message'].includes("Trả lời 4"))) {
                obj.isValid = true;
            }
        });
        e['isValid'] = true;
        var numberOfValues = e.newData.DapAn[0].split('ß').length;
        e.newData.DapAn[1] = _DapAn.slice(0, numberOfValues).join('ß')
    }
    
}
function onRowRemoving(e) {
    if (e.error) {
        // Handle the error here
        console.error("Delete error:", e.error);

        // Optionally, you can show an error message to the user
        alert("Failed to delete the row. Please try again later.");
    }
}
function onSelectionChanged(e) {
    getDataGridInstance().getSelectedRowKeys().done(function (rowData) {
        if (rowData.length > 0)
            $(".dx-datagrid-summary-item.dx-datagrid-text-content").html(`Chọn: ${rowData.length} `);
        else
            $(".dx-datagrid-summary-item.dx-datagrid-text-content").html(`Tổng: ${getDataGridInstance().getDataSource()._totalCount} `);
    });
}
function onEdit(e) {
    sle_QuizType = e.data.quizType;
    getDataGridInstance().option().editing.popup.title = "Cập nhật câu hỏi - " + e.key;
    dapAn = e.data.DapAn;
    _khoi = e.data.Lop;
}
function onNewRow(e) {
    e.data = {
        Id: 0,
        NoiDungPicPath: 'NoImage.png',
        Show: 1
    };
    getDataGridInstance().option().editing.popup.title = "Câu hỏi mới";
    document.getElementById("img01").dataset.idcauhoi = -1;
    sle_QuizType = 0;
    dapAn = "";

}
function onCustomizeItem(item) {
    if (item && item.itemType == "group" && item.caption == "Trả lời") {
        let editRowKey = getDataGridInstance().option('editing.editRowKey');
        let rowIndex = getDataGridInstance().getRowIndexByKey(editRowKey);
        let quizType = getDataGridInstance().cellValue(rowIndex, "quizType");
        setTextboxByQuizType(quizType);
    }
    else if (item && $.inArray(item.dataField, _editColumns) !== -1) {
        item.column.allowEditing = true;
    }
}
function onShowing(e) {
    //Reset Đáp án khi form được mở
    _DapAn = [1, 1, 1, 1, 1, 1, 1, 1];
    // Lấy tất cả các phần tử div có class là "container"
    var divElements = document.getElementsByClassName('dx-field-item-help-text');

    // Duyệt qua từng phần tử div và kiểm tra nội dung của nó
    for (var i = 0; i < divElements.length; i++) {
        var divElement = divElements[i];
        var innerHtmlValue = divElement.innerHTML;

        // Kiểm tra xem nội dung có chứa chuỗi "abcd" hay không
        if (innerHtmlValue.indexOf('{change}') !== -1) {
            // Nếu có, thực hiện các hành động cần thiết với phần tử này
            divElement.innerHTML = "<ul><li>Loại câu hỏi <b>một lựa chọn, sắp xếp, kéo thả, tự luận</b> chỉ lấy đáp án đầu tiên.</li>" +
                "<li>Loại câu hỏi <b>điền khuyết</b> cần đặt những kết quả theo đúng vị trí.</li>" +
                "<li>Loại câu hỏi đúng sai cần xác định Đúng/Sai khi đưa ra nhận định</li>" +
                "</ul>";
        }
        if (innerHtmlValue.indexOf('{anHien}') !== -1) {
            divElement.innerHTML = "<span style=\"color:red\">Câu hỏi sẽ bị ẩn vĩnh viễn nếu bạn chọn <b>ẩn</b></span>";
        }
    }

    //var btns = e.component.content().parent().find(".dx-button.dx-button-has-text");
    //for (var i = 0; i < btns.length; i++) {
    //    var btn = btns[i];
    //    $(btn).dxButton("option", "text", i == 0 ? "Lưu" : "Đóng");
    //    $(btn).dxButton("option", "type", i == 0 ? "success" : "danger");
    //    $(btn).dxButton("option", "icon", i == 0 ? "save":"");
    //}
    setTextboxByQuizType(sle_QuizType);//Thực hiện khóa textbox
    set_DBDapAn(dapAn);
    filterMaKyKTs(_khoi);
}
function onShown(e) {
    //alert('a');
}
function onChange_Khoi(e) {
    _khoi = e.itemData.Value;
    filterMaKyKTs(_khoi);
}
function onChange_QuizType(e) {
    resetAllTextBox();
    var quizType = e.itemData != undefined ? e.itemData.value : e.value;
    setTextboxByQuizType(quizType);
    sle_QuizType = quizType;
    set_DBDapAn();
}
function onChanged_anHien(e) {
    if (e.value == false) {
        Swal.fire("<span style=\"color:red\">Nội dung câu hỏi sẽ bị ẩn vĩnh viễn nếu bạn chọn <b>ẨN</b></span>");
    }
    return e.value;
}
function filterMaKyKTs(khoi) {
    var dbMaKyKTs = getTagBoxInstance("tagMaKyKTs").getDataSource();
    dbMaKyKTs.filter(["Khoi", "contains", `${khoi}`])
    dbMaKyKTs.load();
}
//Thay đổi khóa hoặc không khóa những textbox trả lời tương ứng với từng loại câu hỏi
function setTextboxByQuizType(quizType) {

    if (quizType == _quizType.MotLuaChon) {
        $("input[id$='TraLoi5'").attr("disabled", "true");
        $("input[id$='TraLoi6'").attr("disabled", "true");
        $("input[id$='TraLoi7'").attr("disabled", "true");
        $("input[id$='TraLoi8'").attr("disabled", "true");
    }
    else if (quizType == _quizType.NhieuLuaChon || quizType == _quizType.GhepNoi) {
        $("input[id$='TraLoi5'").removeAttr("disabled");
        $("input[id$='TraLoi6'").removeAttr("disabled");
        $("input[id$='TraLoi7'").removeAttr("disabled");
        $("input[id$='TraLoi8'").removeAttr("disabled");
    }
    else if (quizType == _quizType.TuLuan) {
        $("input[id$='TraLoi1'").attr("disabled", "true");
        $("input[id$='TraLoi2'").attr("disabled", "true");
        $("input[id$='TraLoi3'").attr("disabled", "true");
        $("input[id$='TraLoi4'").attr("disabled", "true");
        $("input[id$='TraLoi5'").attr("disabled", "true");
        $("input[id$='TraLoi6'").attr("disabled", "true");
        $("input[id$='TraLoi7'").attr("disabled", "true");
        $("input[id$='TraLoi8'").attr("disabled", "true");

        $("input[id$='TraLoi1'").attr("value", "TraLoi1");
        $("input[id$='TraLoi2'").attr("value", "TraLoi2");
        $("input[id$='TraLoi3'").attr("value", "TraLoi3");
        $("input[id$='TraLoi4'").attr("value", "TraLoi4");
    }
    //else if (quizType == _quizType.TrueFalse) {
    //    var ids = Array.from({ length: 8 }, (_, i) => `TraLoi${i + 1}`);
    //    ids.forEach((v, i) => {
    //        const btn = $(`#${v}`).dxTextBox("getButton", `btn${v}`);
    //        btn.option("elementAttr", { "class": "" })
    //    })
    //}
    else if (quizType == _quizType.DragWord) {
        $("input[id$='TraLoi1'").removeAttr("disabled");
        $("input[id$='TraLoi2'").removeAttr("disabled");
        $("input[id$='TraLoi3'").removeAttr("disabled");
        $("input[id$='TraLoi4'").removeAttr("disabled");
        $("input[id$='TraLoi5'").removeAttr("disabled");
        $("input[id$='TraLoi6'").removeAttr("disabled");
        $("input[id$='TraLoi7'").removeAttr("disabled");
        $("input[id$='TraLoi8'").removeAttr("disabled");
    }

    //Nếu như là mở lên với lựa chọn là câu hỏi Ghép nối, thì sẽ đổi tiêu đề thành Ghép với...
    //ngược lại thì đều chỉnh nó về Trả lời 5....
    for (var i = 1; i <= 8; i++) {
        if (quizType == _quizType.GhepNoi) {
            if (i >= 5) {
                var id = $(`input[id$='TraLoi${i}'`).attr("id");
                $("label[for='" + id + "']").text(`Ghép với ${i - 4}:`);
            }
        }
        else {
            if (i >= 5) {
                var id = $(`input[id$='TraLoi${i}'`).attr("id");
                $("label[for='" + id + "']").text(`Trả lời ${i}:`);
            }
        }
    }
}
//Hàm dùng để mở số lượng textbox theo tổng số câu trả lời của loại câu hỏi Sắp xếp
function setTextboxByDapAn(e) {//e.value ở đây là 1 Array
    //console.log(e);
    if (sle_QuizType == _quizType.SapXep || sle_QuizType == _quizType.TrueFalse) {
        if (e.value != undefined && e.value.length > 0) {
            for (i = 1; i <= 8; i++) {
                $("input[id$='TraLoi" + i + "'").attr("disabled", "true");
                //Xử lý với những ButtonInTextbox ẩn toàn bộ
                const btn = $(`#TraLoi${i}`).dxTextBox("getButton", `btnTraLoi${i}`);
                btn.option("elementAttr", { "class": "d-none" })
                btn.option("disabled", true);
            }
            var valArray = e.value[0].toString().split('ß');
            if (valArray.length == 3) { $("input[id$='TraLoi4'").attr("value", "@@"); } else { $("input[id$='TraLoi4'").attr("value", ""); }
            valArray.forEach(function (v,i) {
                $("input[id$='" + v + "'").removeAttr("disabled");
                //Xử lý với những ButtonInTextbox hiện theo số lượng
                const btn = $(`#${v}`).dxTextBox("getButton", `btn${v}`);
                btn.option("elementAttr", { "class": "" })
                btn.option("disabled", false);
                if (!e.value[1]) e.value[1] = _DapAn.slice(0, valArray.length).join('ß');
                if (sle_QuizType == _quizType.TrueFalse) changeButtonInTextBox(btn,parseInt(e.value[1].split('ß')[i]),i)
            })
        }
    }
}
function changeButtonInTextBox(button,value,i) {
    if (value == 0) {
        button.option("text", "Sai");
        button.option("value", 0);
        button.option("icon", "remove");
        button.option("type", "danger");
        _DapAn[i] = 0;
    }
    else if (value == 1) {
        button.option("text", "Đúng");
        button.option("value", 1);
        button.option("icon", "check");
        button.option("type", "success");
        _DapAn[i] = 1;
    }
}
function resetAllTextBox() {
    $("input[id$='TraLoi1'").removeAttr("disabled");
    $("input[id$='TraLoi2'").removeAttr("disabled");
    $("input[id$='TraLoi3'").removeAttr("disabled");
    $("input[id$='TraLoi4'").removeAttr("disabled");
    $("input[id$='TraLoi5'").removeAttr("disabled");
    $("input[id$='TraLoi6'").removeAttr("disabled");
    $("input[id$='TraLoi7'").removeAttr("disabled");
    $("input[id$='TraLoi8'").removeAttr("disabled");
    $("input[id$='TraLoi1'").attr("value", "");
    $("input[id$='TraLoi2'").attr("value", "");
    $("input[id$='TraLoi3'").attr("value", "");
    $("input[id$='TraLoi4'").attr("value", "");
    $("input[id$='TraLoi5'").attr("value", "");
    $("input[id$='TraLoi6'").attr("value", "");
    $("input[id$='TraLoi7'").attr("value", "");
    $("input[id$='TraLoi8'").attr("value", "");

    var ids = Array.from({ length: 8 }, (_, i) => `TraLoi${i + 1}`);
    ids.forEach((v, i) => {
        const btn = $(`#${v}`).dxTextBox("getButton", `btn${v}`);
        btn.option("elementAttr", { "class": "d-none" })
    })
}
function set_DBDapAn(dapAn) {
    if (dapAn == "") return;
    //console.log(sle_QuizType);
    var tagbox = getTagBoxInstance("tagBoxDapAn");

    if (sle_QuizType == _quizType.GhepNoi) {
        var val = "TraLoi1╥TraLoi5ßTraLoi2╥TraLoi6ßTraLoi3╥TraLoi7ßTraLoi4╥TraLoi8";
        var newValue = [{ Text: val, Value: val }]
        tagbox.option("value", newValue);
        tagbox.option("disabled", true);
    }
    //else if (sle_QuizType == _quizType.TrueFalse) {
    //    tagbox.option("value", dapAn[0]);
    //}
    else {
        tagbox.option("value", dapAn);
        tagbox.option("disabled", false);
    }
    var dbSource = tagbox.getDataSource();
    dbSource.load();
}
//#endregion
//#region Xử lý hình ảnh
function phongtohinh(img) {
    var modalImg = document.getElementById("img01");
    var captionText = document.getElementById("caption");
    modal.style.display = "block";
    modalImg.src = img.src;
    modalImg.alt = "No image";
    modalImg.dataset.idcauhoi = img.dataset.idcauhoi;
    $("#imgZoom").modal('show');
}
function onClick_DoiHinh() {
    var $input = $("#fileUpload");
    var modalImg = document.getElementById("img01");
    var idCauHoi = modalImg.dataset.idcauhoi;

    $input.change(function () {
        let file = this.files[0];
        const reader = new FileReader();
        reader.addEventListener("load", () => {
            modalImg.src = reader.result;

        }, false);
        if (file) {
            reader.readAsDataURL(file);
            $("#btnLuuHinh").removeAttr("disabled");
            $(".img-thumbnail").attr("src", reader.result);
        }
    });
    $input.trigger('click');
}
function onClick_btnLuuHinh() {
    var $input = $("#fileUpload");
    var modalImg = document.getElementById("img01");
    var idCauHoi = modalImg.dataset.idcauhoi;

    let file = $input[0].files[0];
    var fileData = new FormData();
    fileData.append("file", file);
    fileData.append("idCauHoi", idCauHoi);
    $.ajax({
        url: "QTCauHoi/CapNhatHinh",
        type: "POST",
        contentType: false, // Not to set any content header
        processData: false, // Not to process data
        data: fileData,
        async: true,
        success: function (result) {
            $input.val("");
            DevExpress.ui.notify("Hình ảnh lưu thành công", "success", 1000);
            getDataGridInstance().refresh(false);
            $("#btnLuuHinh").prop("disabled", true);//Khóa button lưu ảnh khi đã lưu thành công nhằm tránh việc người dùng bấm lưu 1 lần nữa mà không có chọn hình ảnh mới
            },
        error: function (xhr, err, mess) {
            if (xhr.status === 500)
                DevExpress.ui.notify(`Không tìm thấy câu hỏi ${mess}. Nếu là tạo mới hãy tạo mới câu hỏi hoàn tất và quay lại cập nhật hình!`, "error", 2000);
        }
    });
}
function getIsMobile() {
    return Boolean(0);
}
//#endregion
//#region Thêm và xóa các câu hỏi khỏi bộ câu hỏi
function themCauHoiVaoBoCauHoi(_matruong) {
    getDataGridInstance().getSelectedRowsData().done(function (rows) {
        var selectedIds = rows.map(function (row) {
            return row.Id;
        });
        if (selectedIds.length > 0) {
            Swal.fire({
                position: 'top',
                title: 'Chọn bộ câu hỏi',
                html: '<div class=form-group><select class="form-control" id="itemList"></select></div>',
                showCancelButton: true,
                preConfirm: function () {
                    return new Promise(function (resolve) {
                        resolve($('#itemList').val());
                    });
                },
                didOpen: function () {
                    // Retrieve the list of items from the database
                    $.ajax({
                        url: '/api/APIQTKyKT/GetForCauHoi',
                        type: 'GET',
                        data: { matruong: _matruong },
                        dataType: 'json',
                        success: function (data) {
                            // Populate the dropdown list with the items
                            $.each(data['data'], function (index, item) {
                                $('#itemList').append('<option value="' + item.Value + '">' + item.Text + '</option>');
                            });
                        },
                        error: function () {
                            Swal.showValidationMessage('Lấy thông tin từ cơ sở dữ liệu thất bại!!!');
                        }
                    });
                    var select = $("#itemList");
                    // Add default option
                    var defaultOption = $('<option>', {
                        value: '',
                        text: 'Chọn một bộ câu hỏi',
                        selected: true,
                        disabled: true
                    });
                    select.prepend(defaultOption);
                }
            }).then(function (result) {
                if (result.isConfirmed) {
                    // User selected an item, do something with it
                    console.log('Selected item: ' + result.value);
                    //Xử lý với các câu hỏi đã chọn
                    console.log('Selected rows: ' + selectedIds);
                    $.ajax({
                        url: '/api/APIQTBoCauHoi/ThemNhieu',
                        type: 'GET',
                        data: { maKyKT: result.value, maCauHois: selectedIds.toString() },
                        success: function () {
                            Swal.fire({
                                text: 'Hoàn thành thêm vào bộ câu hỏi',
                                icon: 'success'
                            });
                            getDataGridInstance().refresh();
                        },
                        error: function (err) {
                            Swal.fire({
                                text: 'Xử lý thất bại: ' + err.responseJSON,
                                icon: 'error'
                            });
                        }
                    });
                }
            });
        }
        else {
            Swal.fire({
                icon: "error",
                toast: true,
                showConfirmButton: false,
                timer: 3000,
                timerProgressBar: true,
                position: 'top-end',
                text: "Chưa chọn câu hỏi. Không thể dùng tính năng này!",
            });
        }
    });//Kết thúc done của getSelectedRowsData
}
function xoaCauHoiKhoiBoCauHoi(_matruong) {
    getDataGridInstance().getSelectedRowsData().done(function (rows) {
        var selectedIds = rows.map(function (row) {
            return row.Id;
        });
        if (selectedIds.length > 0) {
            Swal.fire({
                position: 'top',
                title: 'Chọn bộ câu hỏi',
                html: '<div class=form-group><select class="form-control" id="itemList"></select></div>',
                showCancelButton: true,
                preConfirm: function () {
                    return new Promise(function (resolve) {
                        resolve($('#itemList').val());
                    });
                },
                didOpen: function () {
                    // Retrieve the list of items from the database
                    $.ajax({
                        url: '/api/APIQTKyKT/GetByMaCauHoi',
                        type: 'GET',
                        data: { matruong: _matruong, maCauHois: selectedIds.toString() },
                        dataType: 'json',
                        success: function (data) {
                            // Populate the dropdown list with the items
                            $.each(data['data'], function (index, item) {
                                $('#itemList').append('<option value="' + item.Value + '">' + item.Text + '</option>');
                            });
                        },
                        error: function () {
                            Swal.showValidationMessage('Lấy thông tin từ cơ sở dữ liệu thất bại!!!');
                        }
                    });
                    var select = $("#itemList");
                    // Add default option
                    var defaultOption = $('<option>', {
                        value: '',
                        text: 'Chọn một bộ câu hỏi',
                        selected: true,
                        disabled: true
                    });
                    select.prepend(defaultOption);
                }
            }).then(function (result) {
                if (result.isConfirmed) {
                    // User selected an item, do something with it
                    console.log('Selected item: ' + result.value);
                    //Xử lý với các câu hỏi đã chọn
                    console.log('Selected rows: ' + selectedIds);
                    $.ajax({
                        url: '/api/APIQTBoCauHoi/XoaNhieu',
                        type: 'GET',
                        data: { maKyKT: result.value, maCauHois: selectedIds.toString() },
                        success: function () {
                            Swal.fire({
                                text: 'Hoàn thành các câu hỏi khỏi bộ câu hỏi',
                                icon: 'success'
                            });
                            getDataGridInstance().refresh();
                        },
                        error: function (err) {
                            Swal.fire({
                                text: 'Xử lý thất bại: ' + err.responseJSON,
                                icon: 'error'
                            });
                        }
                    });
                }
            });
        }
        else {
            Swal.fire({
                icon: "error",
                toast: true,
                showConfirmButton: false,
                timer: 3000,
                timerProgressBar: true,
                position: 'top-end',
                text: "Chưa chọn câu hỏi. Không thể dùng tính năng này!",
            });
        }
    });//Kết thúc done của getSelectedRowsData
}
//#endregion
//#region Tạo đề thi
function taoDeThi(_matruong) {
    console.log('Tạo đề thi');
    getDataGridInstance().getSelectedRowsData().done(function (rows) {
        var selectedIds = rows.map(function (row) {
            return row.Id;
        });
        if (selectedIds.length > 0) {
            var tenfile = '';
            Swal.fire({
                width: '100%',
                heightAuto: false,
                position: 'top',
                confirmButtonText: 'Xuất file Word',
                cancelButtonText: 'Hủy',
                title: 'Danh sách các câu hỏi',
                html: '<div id="exportContent" class=form-group><table style="width:100%;height:100%;text-align:left" class="form-control" id="itemList"><tr><th style = "width:50%"></th><th style = "width:50%"></th></tr></table></div>',
                showCancelButton: true,
                preConfirm: function () {
                    return new Promise(function (resolve) {
                        resolve($('#itemList').val());
                    });
                },
                didOpen: function () {
                    Swal.getConfirmButton().disabled = true;
                    // Retrieve the list of items from the database
                    $.ajax({
                        url: '/api/APIQTCauHoi/GetDSTaoDeThi',
                        type: 'GET',
                        data: { matruong: _matruong, maCauHois: selectedIds.toString() },
                        dataType: 'json',
                        success: function (data) {
                            // Populate the dropdown list with the items
                            $.each(data['data'], function (index, item) {
                                if (item.quizType == _quizType.MotLuaChon || item.quizType == _quizType.NhieuLuaChon) {
                                    $('#itemList').append(`
                                        <tr class="text-left font-weight-bold">
                                            <td colspan='2'><b><i>Câu ${index + 1}</i>: ${item.NoiDung}</b></td>
                                        </tr>
                                        ${item.NoiDungPicPath != "NoImage.png" ?
                                            `<tr class="text-left font-weight-bold">
                                            <td><img src='/Images_Store/${item.NoiDungPicPath}' width="100px" height="100px"/></td>
                                        </tr>`: ''}
                                        <tr class="text-left">
                                            <td ${item.DapAn.includes('TraLoi1') ? 'style="text-decoration:underline;font-style:italic"' : ''} >a. ${item.TraLoi1}</td>
                                            <td ${item.DapAn.includes('TraLoi2') ? 'style="text-decoration:underline;font-style:italic"' : ''} >b. ${item.TraLoi2}</td>
                                        </tr>
                                        <tr class="text-left">
                                            <td ${item.DapAn.includes('TraLoi3') ? 'style="text-decoration:underline;font-style:italic"' : ''} >c. ${item.TraLoi3}</td>
                                            <td ${item.DapAn.includes('TraLoi4') ? 'style="text-decoration:underline;font-style:italic"' : ''} >d. ${item.TraLoi4}</td>
                                        </tr>
                                        <tr class="text-left">
                                            ${item.TraLoi5 != null ? `<td ${item.DapAn.includes('TraLoi5') ? 'style="text-decoration:underline;font-style:italic"' : ''} >e. ${item.TraLoi5}</td>` : ''}
                                            ${item.TraLoi6 != null ? `<td ${item.DapAn.includes('TraLoi6') ? 'style="text-decoration:underline;font-style:italic"' : ''} >f. ${item.TraLoi6}</td>` : ''}
                                        </tr>
                                        <tr class="text-left">
                                            ${item.TraLoi7 != null ? `<td ${item.DapAn.includes('TraLoi7') ? 'style="text-decoration:underline;font-style:italic"' : ''} >g. ${item.TraLoi7}</td>` : ''}
                                            ${item.TraLoi8 != null ? `<td ${item.DapAn.includes('TraLoi8') ? 'style="text-decoration:underline;font-style:italic"' : ''} >h. ${item.TraLoi8}</td>` : ''}
                                        </tr>
                                        `);
                                } else if (item.quizType == _quizType.SapXep) {
                                    $('#itemList').append(`
                                        <tr class="text-left font-weight-bold">
                                            <td colspan='4'><b><i>Câu ${index + 1}</i>: ${item.NoiDung}</b></td>
                                        </tr>
                                        <tr class="text-left"><td>a. ${item.TraLoi1}</td></tr>
                                        <tr class="text-left"><td>b. ${item.TraLoi2}</td></tr>
                                        <tr class="text-left"><td>c. ${item.TraLoi3}</td></tr>
                                        <tr class="text-left"><td>d. ${item.TraLoi4}</td></tr>
                                        ${item.TraLoi5 != null ? `<tr class="text-left"><td>e. ${item.TraLoi5}</td></tr>` : ''}
                                        ${item.TraLoi6 != null ? `<tr class="text-left"><td>f. ${item.TraLoi6}</td></tr>` : ''}
                                        ${item.TraLoi7 != null ? `<tr class="text-left"><td>g. ${item.TraLoi8}</td></tr>` : ''}
                                        ${item.TraLoi8 != null ? `<tr class="text-left"><td>h. ${item.TraLoi7}</td></tr>` : ''}
                                        `);
                                } else if (item.quizType == _quizType.GhepNoi) {
                                    $('#itemList').append(`
                                        <tr class="text-left font-weight-bold">
                                            <td colspan='2'><b><i>Câu ${index + 1}</i>: ${item.NoiDung}</b></td>
                                        </tr>
                                        <tr><td>Cột A</td><td>Cột B</td></tr>
                                        <tr class="text-left">
                                            <td>a. ${item.TraLoi1}:</td><td>1. ${item.TraLoi5}</td>
                                        </tr>
                                        <tr class="text-left">
                                            <td>b. ${item.TraLoi2}:</td><td>2. ${item.TraLoi6}</td>
                                        </tr>
                                        <tr class="text-left">
                                            <td>c. ${item.TraLoi3}:</td><td>3. ${item.TraLoi7}</td>
                                        </tr>
                                        <tr class="text-left">
                                            <td>d. ${item.TraLoi4}:</td><td>4. ${item.TraLoi8}</td>
                                        </tr>
                                        <tr><td><b>Đáp án: a=>1; b=>2; c=>3; d=>4</b></td></tr>
                                        `);
                                }
                            });
                            Swal.getConfirmButton().disabled = false;
                        },
                        error: function () {
                            Swal.showValidationMessage('Lấy thông tin từ cơ sở dữ liệu thất bại!!!');
                        },
                        complete: function () {
                            $('.swal2-actions').append('<input id="txtTenFile" class="swal2-styled" placeholder="Nhập tên file"/>');
                        }
                    });
                }
            }).then(function (result) {
                if (result.isConfirmed)
                    Export2Word("exportContent", $("#txtTenFile").val());
            });
        }
        else {
            Swal.fire({
                icon: "error",
                toast: true,
                showConfirmButton: false,
                timer: 3000,
                timerProgressBar: true,
                position: 'top-end',
                text: "Chưa chọn câu hỏi. Không thể dùng tính năng này!",
            });
        }
    });//Kết thúc done của getSelectedRowsData
}
function Export2Word(element, filename = '') {
    // Tìm kiếm và lấy ra tất cả các thẻ <img> trong bảng
    var images = document.getElementById(element).getElementsByTagName('img');

    // Duyệt qua từng hình ảnh và chuyển đổi thành base64
    for (var i = 0; i < images.length; i++) {
        var img = images[i];
        var canvas = document.createElement('canvas');
        canvas.width = 100;
        canvas.height = 100;
        var ctx = canvas.getContext('2d');
        //ctx.drawImage(img, 0, 0, img.width, img.height);
        ctx.drawImage(img, 0, 0, 100, 100);
        var dataURL = '';
        if (img.src.endsWith("png"))
            dataURL = canvas.toDataURL('image/png');
        else
            dataURL = canvas.toDataURL('image/jpeg');// Hoặc 'image/png' tùy thuộc vào định dạng hình ảnh
        img.src = dataURL;
    }
    var preHtml = "<html xmlns:o='urn:schemas-microsoft-com:office:office' xmlns:w='urn:schemas-microsoft-com:office:word' xmlns='http://www.w3.org/TR/REC-html40'><head><meta charset='utf-8'><title>Export HTML To Doc</title></head><body>";
    var postHtml = "</body></html>";
    var html = preHtml + document.getElementById(element).innerHTML + postHtml;

    var blob = new Blob(['\ufeff', html], {
        type: 'application/vnd.openxmlformats-officedocument.wordprocessingml.document'
    });

    // Specify link url
    var url = 'data:application/vnd.ms-word;charset=utf-8,' + encodeURIComponent(html);

    // Specify file name
    filename = filename ? filename + '.doc' : 'document.doc';

    // Create download link element
    var downloadLink = document.createElement("a");

    document.body.appendChild(downloadLink);

    if (navigator.msSaveOrOpenBlob) {
        navigator.msSaveOrOpenBlob(blob, filename);
    } else {
        // Create a link to the file
        downloadLink.href = url;

        // Setting the file name
        downloadLink.download = filename;

        //triggering the function
        downloadLink.click();
    }
    document.body.removeChild(downloadLink);
}
//#endregion
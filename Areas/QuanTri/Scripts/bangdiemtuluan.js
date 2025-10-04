var rowData, rowIndex;
var autoNext = false;
var columnName = "DapAnHocSinhChon";

function nextToAnswer(s) {
    rowIndex++;
    rowData = gridInstance().getKeyByRowIndex(rowIndex);

    var e = {
        data: rowData,
        rowIndex: rowIndex,
        column: {
            dataField: columnName
        },
        value: rowData[columnName]
    };
    onCellClick(e);
}
function disableNextButton(curentRowIndex,maxRowCount) {
    if (curentRowIndex >= maxRowCount) {
        document.getElementById("btnNextToAnswer").setAttribute('disabled','')
    }
}
function onCellClick(e) {
    if (e.column.dataField === columnName) {
        console.log("Cell clicked: " + e.data.ChiTietId);
        const maxRowIndex = gridInstance().getDataSource().items().length - 1;
        rowData = e.data;
        rowIndex = e.rowIndex;


        $.ajax({
            url: 'QTChamDiem/GetChiTietBaiLam',
            method: "POST",
            data: { chiTietId: e.data.ChiTietId },
            beforeSend: function () {
                document.querySelector("#popup_ChiTietBaiLam .modal-body").innerHTML = popupDefaultInnerHTML;
                $("#popup_ChiTietBaiLam").modal("show");
            },
            success: function (data) {
                document.querySelector("#popup_ChiTietBaiLam").innerHTML = data;
                disableNextButton(rowIndex, maxRowIndex);
                const tuDongChuyen = document.getElementById("chkAutoNext");
                const btnNext = document.getElementById("btnNextToAnswer");
                tuDongChuyen.addEventListener("change", () => {
                    autoNext = tuDongChuyen.checked;
                });
                tuDongChuyen.checked = autoNext;

                const onClosedModal = function () {
                    console.log("Modal đã đóng");
                    const iframe = document.getElementById('video-' + e.data.ChiTietId);
                    if (iframe) {
                        iframe.src = null;
                    }
                    $('#popup_ChiTietBaiLam').off('hidden.bs.modal', onClosedModal);
                }
                $('#popup_ChiTietBaiLam').on('hidden.bs.modal', onClosedModal);
            },
            error: function (err) {
                //console.log(err);
                Swal.fire({
                    html: err.responseText,
                    icon: 'error',
                    title:'Lỗi không tồn tại'
                }).then((isConfirm) => {
                    if (isConfirm) {
                        $("#popup_ChiTietBaiLam").modal("hide");
                    }
                });
            }
        })
    }
}
function onClick_LuuDiem(chiTietId) {
    $.ajax({
        url: 'QTChamDiem/LuuDiemTuLuan',
        type: 'GET',
        data: {
            nhanXetGV: $('#nhanxetcuagv').val(), chiTietId: chiTietId, diem: $("#txtDiemChiTiet").val(), luaChon: rowData.DapAnHocSinhChon},
        dataType: 'json',
        success: function (data) {
            rowData.DiemChiTiet = data;
            gridInstance().repaintRows(rowIndex);
            DevExpress.ui.notify("Đã lưu điểm", "success");

            const tuDongChuyen = document.getElementById("chkAutoNext");
            const btnNext = document.getElementById("btnNextToAnswer");
            if (tuDongChuyen.checked == true) {
                btnNext.click();
            }
        },
        error: function (err) {
            Swal.fire({
                html: err.responseJSON,
                showConfirmButton: true,
                confirmButtonText:'Đóng',
            });
            console.log(err);
        }
    });
}
//Code for Index==========================================================
const popupDefaultInnerHTML = document.querySelector("#popup_ChiTietBaiLam .modal-body").innerHTML;
function customText(e) {
    return (e.valueText || "Chưa có");
}
function gridInstance() {
    return $("#gridBangDiem").dxDataGrid("instance");
}
function phongtohinh(e) {
    var picPath = e.dataset.src;
    Swal.fire({
        imageUrl: `${picPath}`,
        imageAlt: 'Custom image',
        showConfirmButton: false,
        showCloseButton:true,
    })
}

function reloadData(e) {
    e.component.getDataSource().reload();
}
function getLop() {
    return $(`#tenLop`).dxSelectBox("instance");
}
function onClick_ShowHide(e) {
    e.classList.toggle("fa-angle-double-up");
    e.classList.toggle("fa-angle-double-down");
    if ($(e).hasClass("fa-angle-double-down")) {
        $(".item_toggle").fadeOut();
    }
    else { $(".item_toggle").fadeIn() }
}
function onClick_TinhDiemTuLuan() {
    $.ajax({
        url: 'QTChamDiem/TinhDiemTuLuan',
        type: "GET",
        //dataType:'json',
        //contentType: "html", // Not to set any content header
        data: { kyKTId: $("#maKyKT").dxSelectBox("instance").option("value"), lop: $("#tenLop").dxSelectBox("instance").option("text") },
        success: function () {
            Swal.fire({
                icon: 'info',
                //text: 'Lỗi lấy dữ liệu',
                title: 'Tính điểm bài làm hoàn tất! Có thể báo điểm cho học sinh.',
                timer: 2000,
                showConfirmButton: false,
            });
        },
        error: function (xhr, textStatus, errorThrown) {
            console.log('Lỗi tính điểm');
            Swal.fire({
                icon: 'question',
                text: xhr.responseText,
                title: textStatus.toUpperCase() + ' ' + errorThrown,
                timer: 2000,
                showConfirmButton: false,
            });
        }
    });
}

$("#btnLoad").click(function () {
    $.ajax({
        url: 'QTChamDiem/GetBaiLam',
        type: "GET",
        //contentType: "html", // Not to set any content header
        data: { maKyKT: $("#maKyKT").dxSelectBox("instance").option("value"), tenLop: $("#tenLop").dxSelectBox("instance").option("text"), tenTaiKhoan: "@AuthHelper.GetLoggedInUserInfo().TenTaiKhoan" },
        success: function (data) {
            $('#dvContainer').html(data);
        },
        error: function (xhr, textStatus, errorThrown) {
            Swal.fire({
                icon: 'question',
                //text: 'Lỗi lấy dữ liệu',
                title: xhr.responseText,
                timer: 2000,
                showConfirmButton: false,
            });
        }
    });
});
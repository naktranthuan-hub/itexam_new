var ctrlKey = true;
var e_m, mbd_m, isOpen = false;

function onCellDbClick(e) {
    console.log(e);
    onClickXemBaiLam(e.data.MaBangDiem);
}
function onClick_Refresh() {
    console.log('Click on refresh');
    if (e_m) {
        $(".btn.btnRefresh").attr('disabled', true)
        new Promise(() => {
            onClickXemBaiLamAll(e_m);
        }).then(() => {
            $(".btn.btnRefresh").attr('disabled', false);
        });
    }
    else {
        $(".btn.btnRefresh").attr('disabled', true)
        new Promise(() => {
            onClickXemBaiLam(mbd_m);
        }).then(() => {
            $(".btn.btnRefresh").attr('disabled', false)
        });
    }
    //$(".modal-backdrop").remove();
}

function onClick_Dong() {
    $("#popup_ChiTietBaiLam").modal('hide');
    $(".modal-backdrop").remove();
}
function onClickXemBaiLamAll(e) {
    //Swal.fire(`Mã học sinh: ${maHocSinh}--Tên kỳ kiểm tra: ${tenKyKT}`);//dùng ajax lấy dữ liệu từ db chuyển sang partialView và hiển thị modal trong partialView
    $.ajax({
        url: "/QuanTri/QTBangDiem/GetDataChiTietBangDiem",
        method: "POST",
        data: { tenKyKT: e.column.dataField, maHocSinh: e.row.data.MaHocSinh },
        beforeSend: function () {
            $(".btnRefresh>.spinner-border").attr('hidden', false);
        },
        success: function (data) {
            $("#popup_ChiTietBaiLam").html(data);
            $("#popup_ChiTietBaiLam").modal("show");
            $(".btnRefresh>.spinner-border").attr('hidden', true);
            e_m = e;
        },
        error: function (xhr, status, error) {
            // Xử lý lỗi
            console.error('Có lỗi xảy ra:', error);
            $(".btnRefresh>.spinner-border").attr('hidden', true);
            // Hiển thị thông báo lỗi cho người dùng
            Swal.fire({
                icon: 'error',
                title: 'Oops...',
                text: 'Bảng điểm của học sinh đã không còn tồn tại! Hãy làm mới lại dữ liệu',
            });
        }
    })
}
function onClickXemBaiLam(maBangDiem) {
    //Swal.fire(`Mã bảng điểm: ${maBangDiem}`);//dùng ajax lấy dữ liệu từ db chuyển sang partialView và hiển thị modal trong partialView
    $.ajax({
        url: "/QuanTri/QTBangDiem/GetDataChiTietBangDiem",
        method: "GET",
        data: { maBangDiem: maBangDiem },
        beforeSend: function () {
            $(".btnRefresh>.spinner-border").attr('hidden', false);
        }, success: function (data) {
            $("#popup_ChiTietBaiLam").html(data);
            $("#popup_ChiTietBaiLam").modal("show");
            $(".btnRefresh>.spinner-border").attr('hidden', true);
            mbd_m = maBangDiem;
        },
        error: function (xhr, status, error) {
            // Xử lý lỗi
            console.error('Có lỗi xảy ra:', error);
            $(".btnRefresh>.spinner-border").attr('hidden', true);
            // Hiển thị thông báo lỗi cho người dùng
            Swal.fire({
                icon: 'error',
                title: 'Oops...',
                text: 'Bảng điểm của học sinh đã không còn tồn tại! Hãy làm mới lại dữ liệu',
            });
        }
    })
}
function onClickTinhDiem(e) {
    console.log(e.row.data.MaBangDiem);
    var dGrid = e.component;
    var rIndex = e.rowIndex;
    $.ajax({
        url: "/QuanTri/QTBangDiem/XuLyTinhDiem",
        method: "GET",
        data: { maBangDiem: e.row.data.MaBangDiem },
        success: function (data) {
            dGrid.cellValue(rIndex, "Diem", data);
        }
    })
}
function onClickLamBaiLai(e) {
    Swal.fire({
        html: `Bạn <b>${e.row.data.HoTen}</b> sẽ được làm bài lại?`,
        title: 'Xác nhận',
        icon:'question',
        showConfirmButton: true,
        showCancelButton:true,
    }).then((data) => {
        if (data.isConfirmed) {
            console.log(e.row.data.MaBangDiem);
            var dGrid = e.component;
            var rIndex = e.rowIndex;
            $.ajax({
                url: "/QuanTri/QTBangDiem/LamBaiLai",
                method: "GET",
                data: { maBangDiem: e.row.data.MaBangDiem },
                success: function (data) {
                    if (data == true)
                        Swal.fire("Đã xử lý thành công!", 1000);
                    else
                        Swal.fire(data.message);
                }
            })
        }
        else {
            //Swal.fire(`Bạn <b>${e.row.data.HoTen}</b> không được làm bài lại`);
        }
    })
    
}
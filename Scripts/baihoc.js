function onClick_ReadMore(sender,id) {
    $.ajax({
        url: "../BaiHoc/NoiDungBaiHoc",
        method: "GET",
        data: { BaiHocId: id },
        beforeSend: () => {
            $(sender).children().each(function () {
               $(this).toggle();
            });
        },
        success: function (html) {
            $("#NoiDungBaiHocContainer").html(html);
            $("#NoiDungBaiHoc").modal("show");
        },
        complete: function () {
            $(sender).children().each(function () {
                $(this).toggle();
            });
        }
    });
}

function setActivePage(pageValue) {

    $(".baihoc.page-item").each(function () {
        $(this).removeClass("active");
        $(this).addClass("baihoc"); $(this).addClass("page-item");
    })
    // Kiểm tra và sử dụng giá trị của tham số page
    if (pageValue == null) {

        pageValue = 1;
    }
    $(".page-" + pageValue).addClass("active");
}



function onClick_DangNhap() {
    window.location.href = "/TaiKhoan/DangNhap/?AutoPopupLogin=true";
}
function loadContent(page) {
    var searchString = encodeURIComponent($("input[name=\"searchString\"]").val());
    $.ajax({
        url: `/baihoc/content?page=${page}&searchString=${searchString}`,
        method: 'GET',
        success: function (html) {
            $(".card-body .content").html(html);
            setActivePage(page);
        }
    });
}
function searchContent(page) {
    var searchString = $("input[name=\"searchString\"]").val();
    var encodedSearchString = encodeURIComponent(searchString);
    $(".card-body .content").load(`/baihoc/content?page=${page}&searchString=${encodedSearchString}`, function () {
        $(".pagination").load("/baihoc/paging");
    });
}
function filterContent(page) {
    var monHocId = $("select[name=\"monHocId\"]").val();
    var khoiId = $("select[name=\"khoiId\"]").val();
    var chuDeId = $("select[name=\"chuDeId\"]").val();
    $(".card-body .content").load(`/baihoc/content?page=${page}&monHocId=${monHocId}&khoiId=${khoiId}&chuDeId=${chuDeId}`, function () {
        $(".pagination").load("/baihoc/paging");
    });
}
class Log {
    #action;
    constructor(action="") {
        this.#action = action;
    }
    /**
     * Gán giá trị cho Module - tên bảng nhận thay đổi dữ liệu
     * @param {any} actionName
     */
    _setAction(actionName) {
        this.#action = actionName;
    }
    write(message, withWrite = false) {
        if (withWrite) this.save(message);
        console.log(message);
    }
    save(message) {
        console.log(message);
        const log = JSON.stringify(new { Message: message, UserName: thongTinHocSinh.HoTen,Module:this.#action });
        $.ajax({
            url: 'Service_BaiLam/WriteLog',
            data: log,
            success: () => {
                this.write(message);
            },
            error: () => {
                this.error(message);
            }
        })
    }
    error(message) {
        console.error(message);
    }
};

/**
 * Đối tượng ThongBao chứa các phương thức để hiển thị thông báo popup.
 * @namespace ThongBao
 */
class ThongBao {
    constructor() { }
    /**
     * Hiển thị một popup tùy chỉnh.
     * @param {string} title - Tiêu đề của popup.
     * @param {string} text - Nội dung văn bản của popup.
     */
    customPopup(title, text) {
        Swal.fire({
            title: title,
            text: text,
            icon: 'info',
            showCancelButton: false,
            showConfirmButton: false,
            allowOutsideClick: false,
            customClass: {
                confirmButton: "background-primary",
                cancelButton: "background-danger",
            }
        });
    }
    /**
     * Hiện thị thông báo lấy dữ liệu thành công.
     * Cần bấm nút OK để bắt đầu làm bài
     */
    thanhCong() {
        Swal.fire({
            title: 'Dữ liệu đã được tải xong',
            text: 'Click "OK" để bắt đầu làm bài',
            icon: 'success',
            showConfirmButton: true,
            allowOutsideClick: false,
            customClass: {
                confirmButton: "background-primary",
                cancelButton: "background-danger",
            }
        }).then((result) => {
            if (result.isConfirmed) {
                //Nhấn vào nút OK sẽ tiến hành
                //1. Gửi sự kiện click đến btn1
                //2. Tính giờ làm bài
                $("#btnSTT1").trigger("click");
                timer.start();
            }
        });
    }
    /**
     * Hiện thị thông báo lỗi.
     * @param {string} text - Nội dung văn bản của popup.
     */
    loi(text) {
        Swal.fire({
            title: 'Lỗi',
            text: text,
            icon: 'error',
            showConfirmButton: true,
            allowOutsideClick: false,
            customClass: {
                confirmButton: "background-primary",
                cancelButton: "background-danger",
            }
        });
    }
    /**
     * Hiển thị điểm bài làm của học sinh
     * @param {string} diem - Điểm bài làm
     * @param {string} hoTen - Họ tên học sinh
     */
    hienThiDiem(diem, hoTen) {
        Swal.fire({
            html: `<div class="purples">${hoTen}</br><span class="diem mint">${diem} points</span></div>`,
            showCancelButton: false,
            showConfirmButton: false,
            allowOutsideClick: true,
            //width:"49%",
            backdrop: true,
            background: "#fff url(../../Content/Image/pngkit_gold-picture-frame.png) right bottom no-repeat",
            customClass: {
                confirmButton: "background-primary",
                cancelButton: "background-danger",
                popup: "hienthidiem",
            },
            didOpen: () => {
                // Bắt đầu hiệu ứng pháo hoa khi popup mở
                animate();
            },
            willClose: () => {
                // Tắt pháo hoa khi popup đóng
                canvas.remove();
            }
        });
    }
    /**
     * Hiển thị thông báo không thể chọn đáp án khác
     */
    khoaTraLoi() {
        Swal.fire({
            html: 'Không thể chọn đáp án khác khi:<ol><li>1. Đã nộp bài</li><li>2. Hết giờ làm bài</li><li>3. Thoát khỏi bài kiểm tra vượt quá số lần cho phép</li></ol>',
            width: 668,
            showConfirmButton: false,
            toast: true,
            position: 'center',
            timer: 3000,
            timerProgressBar: true,
            background: 'var(--traloisai)',
            color: 'white',
        });
    }
    /**
     * Hiển thị thông báo xác nhận nộp bài - Yêu cầu người dùng xác nhận
     * - Chọn "Xác nhận" để nộp bài
     * - Chọn "Hủy" để quay lại làm bài
     */
    showXacNhanNopBai() {
        Swal.fire({
            title: "Bạn có chắc muốn nộp bài!",
            html: "Hãy đảm bảo rằng tất cả các câu hỏi đã được trả lời!",
            showConfirmButton: true,
            showCancelButton: true,
            confirmButtonText: "Xác nhận",
            cancelButtonText: "Hủy",
            icon: "question",
            customClass: {
                confirmButton: "background-primary",
                cancelButton: "background-danger",
            }
        }).then((result) => {
            if (result.isConfirmed) {
                log.write("Xác nhận nộp bài thành công!");
                timer.stop();
                baiLam.chamDiem()
            } else {
                log.write("Hủy nộp bài!");
                //Khi chọn hủy thì sẽ hiện thông báo này và tự tắt sau 2 giây
                Swal.fire({
                    title: "Hủy nộp bài",
                    text: "Bạn đã hủy quá trình nộp bài",
                    icon: "info",
                    showCancelButton: false,
                    showConfirmButton: false,
                    timer: 2000
                })
            }
        })
    }

}//Close ThongBao

class ThoiGian {
    constructor(duration, options = {}) {
        // Cấu hình mặc định
        this.duration = duration; // Tổng thời gian (giây)
        this.remaining = duration;
        this.isRunning = false;
        this.intervalId = null;

        // Element hiển thị
        this.$phut = $('#phut');
        this.$giay = $('#giay');

        // Callbacks
        this.onEnd = options.onEnd || function () { };
        this.onUpdate = options.onUpdate || function () { };

        /// Thời gian cập nhật server (giây) tự động gửi thông tin thời gian làm bài còn lại đến server
        this.thoiGianCapNhat = options.thoiGianCapNhat || 30; // Mặc định 30 giây
        this.sleepTime = this.thoiGianCapNhat;
    }
    /**
     * Bắt đầu đếm thời gian
     * @returns
     */
    start() {
        log.write("Bắt đầu tính giờ " + Date());
        if (this.isRunning) return;
        this.isRunning = true;

        this.intervalId = setInterval(() => {
            this.remaining--;
            this.sleepTime--;
            this._capNhatGiaoDien();

            // Xử lý hết giờ
            if (this.remaining <= 0) {
                this.stop();
                this.onEnd(); // false = không phải nộp bài
                log.write("Hết giờ làm bài!");
                return;
            }

            // Cập nhật tự động server mỗi khoảng thời gian
            if ((this.remaining % this.thoiGianCapNhat === 0 || this.remaining <= 0) && this.sleepTime <= 0) {
                this.onUpdate(this.remaining);
                this.resetSleepTime();
            }
        }, 1000);
    }
    /**Dừng đếm thời gian*/
    stop() {
        clearInterval(this.intervalId);
        this.isRunning = false;
        this._capNhatGiaoDien(); // Đảm bảo hiển thị 00:00
        this.onUpdate(0);
        return 'Đã dừng';
    }
    /**Khởi động lại thời gian nghỉ (thời gian không làm gì) để đảm bảo 
     * 1 là học sinh trả lời sẽ gửi cập nhật
     * 2 là cách đúng 1 khoảng thời gian sẽ gửi cập nhật*/
    resetSleepTime() {
        this.sleepTime = this.thoiGianCapNhat;
    }
    /**Khởi động lại bộ đếm thời gian*/
    reset() {
        this.stop();
        this.remaining = this.duration;
        this._capNhatGiaoDien();
    }
    /**
     * Gán thời gian cho bộ đếm
     * @param {number} sec
     */
    setDuration(sec) {
        this.duration = sec;
        this.remaining = sec;
    }
    _capNhatGiaoDien() {
        const phut = Math.floor(this.remaining / 60);
        const giay = this.remaining % 60;

        this.$phut.text(this._format(phut));
        this.$giay.text(this._format(giay));
    }

    _format(num) {
        num = num < 0 ? 0 : num;
        return num < 10 ? `0${num}` : num;
    }
}
// Khởi tạo và sử dụng ==============================================
/**
 * @type {ThoiGian}
 */
const timer = new ThoiGian(5000, { // 10 phút = 600 giây
    thoiGianCapNhat: 20, //cứ mỗi thời gian đó nó sẽ tiếng hành cập nhật thời gian làm bài còn lại lên hệ thống
    onEnd: ()=> {
        hetthoigian();
        if(timer.duration!=0)
            capnhatthoigianhetgio(0);
        baiLam.allow_lambai = false;
    },
    onUpdate: (sec) => {
        if(timer.isRunning)
            capnhatthoigianhetgio(sec);
    }
});
// Hàm hiện có giữ nguyên ============================================
function hetthoigian(){
    const btns = $("#navCauHoi").find("button");
    btns.addClass("disabled").removeClass("btn-default");

    $(".luudulieu").attr("disabled", true).addClass("disabled");

    Swal.fire({
        title: 'Đã hết thời gian làm bài',
        icon: 'warning',
        showConfirmButton: true,
        timer: 3000,
        timerProgressBar: true,
        confirmButtonText: 'Đóng',
        allowOutsideClick: false,
        customClass: { confirmButton: 'background-primary' }
    });
}
function capnhatthoigianhetgio(sec) {
    var mabd = document.getElementById("MaBangDiem").value;
    $.ajax({
        method: "POST",
        url: "Service_BaiLam/CapNhatThoiGianLamBai",
        data: { maBangDiem: mabd, thoiGianConLai: sec },
        success: (data) => {
            if (data) {
                baiLam.thoiGianConLai = sec;
            }
            log.write('Cập nhật thành công! Còn lại: ' + sec+ ' giây.');
        },
    });
}
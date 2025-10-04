class HocSinh {
    #hoTen; #lop;
    constructor() { }
    _setHoTen(hoTen) {
        this.#hoTen = hoTen;
    }
    _setLop(lop) {
        this.#lop = lop;
    }
    get hoTen() { return this.#hoTen; }
    get lop() { return this.#lop; }
}
/**@type {HocSinh} */
const hocSinh = new HocSinh();
class BaiLam {
    #maBangDiem = 0;
    #thoiGianConLai = 5000;
    #allow_lambai = true;
    constructor(maBangDiem=0, thoiGianConLai=0) {
        this.#maBangDiem = maBangDiem;
        if (thoiGianConLai==0) this.#thoiGianConLai = timer.remaining;
        else this.#thoiGianConLai = thoiGianConLai;
    }
    set maBangDiem(maBangDiem) {
        this.#maBangDiem = maBangDiem;
    }
    get khoaTraLoi() {
        return !this.#allow_lambai || timer.remaining <= 0;
    }
    /**
     * Gán giá trị cho phép làm bài
     * @param {bool} value 
     */
    set allow_lambai(value) {
        this.#allow_lambai = value;
    }
    get allow_lambai() {
        return this.#allow_lambai
    }
    get maBangDiem() {
        return this.#maBangDiem;
    }
    set thoiGianConLai(sec) {
        this.#thoiGianConLai = sec;
    }
    /**Dùng đổi màu các button thứ tự câu hỏi*/
    khoiPhucBaiLam() {
        const btnSTT = document.getElementsByName("STT");
        const dapAnHocSinhChon = document.getElementsByName("DapAnHocSinhChon");
        dapAnHocSinhChon.forEach((v, i) => {
            if (v.value != _chuaTraLoi && v.value.indexOf('ß-1') < 0 && v.value.indexOf('-1ß') < 0) {
                const elementStt = document.getElementById(btnSTT[i].value);
                elementStt.classList.add("traloi");
            }
        });
    }
    /**
     * Hàm lấy thông tin bảng điểm từ DB
     * @param {JSON} model
     * @returns
     */
    getThongTinBangDiem(model) {
        return new Promise((resolve, reject) => {
            $.ajax({
                url: "LamBaiv3/_getThongTinBangDiem",
                type: "POST",
                contentType: 'application/json',
                data: JSON.stringify(model),
                dataType: "html",
                beforeSend: function () {
                    thongBao.customPopup('Đang gửi yêu cầu dữ liệu', 'Xin hãy chờ...');
                },
                success: function (response) {
                    $("#slideChiTietCauHoi>.carousel-inner").html(response);
                    console.log('Đã lấy xong thông tin bài làm!');
                    thongBao.thanhCong();
                    resolve(response); // Hoàn thành Promise
                },
                error: function (error) {
                    thongBao.loi(error.responseText);
                    reject(error); // Lỗi Promise
                },
            });
        })
    }
    /**
     * Hàm lưu câu trả lời của học sinh
     * @param {int} chiTietBangDiemId Mã chi tiết bảng điểm
     * @param {string} noiDungTraLoi Nội dung học sinh trả lời
     */
    luuTraLoi(chiTietBangDiemId, noiDungTraLoi){
        Swal.fire({
            html: `<span style="color:white">Câu hỏi <b>\"${thuTuCauHoi}\"</b> đã được lưu!</span>`,
            icon: 'success',
            width: 400,
            showConfirmButton: false,
            toast: true,
            position: 'bottom-start',
            timer: 1000,
            background: '#03a4ed',
        });
        //Gọi API lưu câu hỏi trực tuyến
        $.ajax({
            url: "Service_BaiLam/LuuDapAn",
            type: 'POST',
            data: { chiTietBangDiemId: chiTietBangDiemId, noiDungTraLoi: noiDungTraLoi, maBangDiem: this.#maBangDiem, thoiGianConLai: timer.remaining },
            success: function (data) {
                log.write(`Lưu câu hỏi ${thuTuCauHoi} thành công vào DB.`);
            },
            error: function (err) {
                thongBao.loi(err.responseText);
                log.error(err.responseText);
            }
        });
        //Reset sleepTime
        timer.resetSleepTime();
    }
    /**Tiến hành gửi lệnh chấm điểm*/
    chamDiem() {
        this.#allow_lambai = false;//Không để học sinh tiếp tục làm bài
        $.ajax({
            url: "Service_BaiLam/ChamDiem",
            type: 'GET',
            data: { maBangDiem: this.#maBangDiem, thoiGianConLai: this.#thoiGianConLai },
            success: function (data) {
                // Hiển thị thông báo thành công
                thongBao.hienThiDiem(data.diem, hocSinh.hoTen);
                log._setAction = "Chấm điểm";
                log.write(`Chấm điểm ${hocSinh.hoTen}`);
            },
            error: function (err) {
                thongBao.loi(err.responseText);
                log.error(err.responseText);
            }
        });
    }
}
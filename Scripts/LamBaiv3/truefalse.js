
class TrueFlase {
    tempDapAns = {};
    #currentQuizId = null;
    #soluongDapAn = null;
    #chiTietBangDiemId = null;
    constructor(currentQuizId, soluongDapAn) {
        this.#currentQuizId = currentQuizId;
        this.#soluongDapAn = soluongDapAn;
        this.$dapAnHocSinhChon = document.getElementById(`TraLoiCuaHocSinh_${this.#currentQuizId}`);
        this.#chiTietBangDiemId = document.getElementById(`chiTietBangDiemId_${this.#currentQuizId}`).value;
        this.init();
    }
    init() {
        if (!this.tempDapAns[this.#currentQuizId]) {
            const traLoiArray = Array.from({ length: this.#soluongDapAn }, (_, index) => `TraLoi${index + 1}`);
            this.tempDapAns[this.#currentQuizId] = {
                currentQuizId: this.#currentQuizId,
                dapAn: new Array(this.#soluongDapAn).fill(-1),
                traLoi: traLoiArray,
                oldvalue: "-1"
            };
        }
        // Gán sự kiện cho các select trong phần truefalse
        $(`#truefalse-${this.#currentQuizId} select`).each((index, element) => {
            $(element).on("change", () => this.#onSelectChangeHandel(element));
            $(element).on("focus", () => this.#onFocusHandel(element));
        });
    }
    /**Sự kiện khi focus vào select*/
    #onFocusHandel(element) {
        this.tempDapAns[element.dataset.quizid].oldvalue = element.value;
    }
    #onSelectChangeHandel(element) {
        let currentQuizId = element.dataset.quizid;
        let indexTraLoi = element.dataset.indextraloi;
        let TraLoi = element.dataset.traloi;
        let selectedValue = element.value;
        let oldValue = this.tempDapAns[currentQuizId].oldvalue;

        var khoaDoiTraLoi = baiLam.khoaTraLoi&&false;
        if (khoaDoiTraLoi) {
            thongBao.khoaTraLoi();
            selectedValue = oldValue;
            element.value = oldValue;
        } else {
            this.tempDapAns[currentQuizId].dapAn[parseInt(indexTraLoi) - 1] = selectedValue;
            this.tempDapAns[currentQuizId].traLoi[parseInt(indexTraLoi) - 1] = TraLoi;
            baiLam.luuTraLoi(this.#chiTietBangDiemId,this.getDapAn);
        }
    }
    get getDapAn() {
        var daxong = true;
        let strResult = "";
        if (this.tempDapAns[this.#currentQuizId]) {
            const tempdapAn = this.tempDapAns[this.#currentQuizId];

            //Xây dựng lại trả lời và đáp án từ các giá trị từ client
            //do có thể nó được khôi phục từ bài làm trước
            tempdapAn.traLoi.forEach((v, i) => {
                tempdapAn.dapAn[i]=$(`#truefalse-${this.#currentQuizId} select.traloi-${v}`).val();
            })

            $.each(tempdapAn.dapAn, (index, value) => {
                if (value == -1 || value == "-1") {
                    daxong = false;
                    return false;
                }
            })

            strResult = tempdapAn.traLoi.join('ß') + '╥' + tempdapAn.dapAn.join('ß');
            if (daxong) {
                btn.addClass("traloi");
            }
            else {
                btn.removeClass("traloi");
            }
        }
        return strResult;
    }
    /**Khóa các select*/
    disableSelect() {
        // Disable all select elements in the truefalse section
        for (var key in this.tempDapAns) {
            $(`#truefalse-${key} select`).each(function (index, element) {
                element.disabled = true;
            });
        }

    }
}

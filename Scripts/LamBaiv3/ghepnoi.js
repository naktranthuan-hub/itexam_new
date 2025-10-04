class GhepNoi {
    #container = null;
    $dapAnHocSinhChon = null;
    #currentQuizId = null;

    #selectedCotA = null;
    #selectedCotB = null;
    #currentSelect = null;

    #srcDong = null;
    #toDong = null;

    #srcElement = null;
    #srcElementAtA = null;
    #toElement = null;
    #toElementAtB = null;
    #srcInnerHTML = null;
    /**
     * 
     * @param {number} cauHoiId Mã câu hỏi
     */
    constructor(cauHoiId) {
        this.#container = document.querySelector(`#ghepNoiContainer_${cauHoiId}`);
        this.#currentQuizId = cauHoiId;
        this.$dapAnHocSinhChon = document.querySelector(`#TraLoiCuaHocSinh_${cauHoiId}`);
        this.#initEvents();
    }
    /**
     * Reset lại câu trả lời của Ghép nối
     * @param {number} cauHoiId Mã câu hỏi
     */
    resetConnectQuestion(cauHoiId) {
        btn.removeClass("traloi");
        this.#container = document.querySelector(`#ghepNoiContainer_${cauHoiId}`);
        $.each(this.#container.children, (i, v) => {
            $.each(v.children, (j, vv) => {
                vv.classList.remove("connected","hover","selected");
            })
        })
        if (this.$dapAnHocSinhChon.value != _chuaTraLoi)
            this.$dapAnHocSinhChon.value = _chuaTraLoi;
            this._luuDapAn();
    }
    
    #initEvents() {
        // Event delegation cho click và drag-drop
        this.#container.addEventListener('click', (e) => this.#handleClick(e));
        this.#container.addEventListener('dragstart', (e) => this.#onDragStart(e));
        this.#container.addEventListener('dragenter', (e) => this.#onDragEnter(e));
        //this.#container.addEventListener('dragover', (e) => this.#onDragOver(e));
        this.#container.addEventListener('dragleave', (e) => this.#onDragLeave(e));
        //this.#container.addEventListener('drop', (e) => this.#onDrop(e));
        this.#container.addEventListener('dragend', (e) => this.#onDragEnd(e));
    }
    /**
     * Bắt đầu kéo một phần tử 
     * @param {any} e
     */
    #onDragStart(e) {
        //log.write("Ghép nối - Bắt đầu kéo!")
        this.#srcElement = e.srcElement;
        this.#currentQuizId = this.#srcElement.dataset.quizid;
        this.#srcDong = this.#srcElement.dataset.vitriDong;
        this.#srcInnerHTML = e.srcElement.innerHTML;
        this.#srcElementAtA = document.getElementById(`dapAn-cot-a_${this.#currentQuizId}_${this.#srcDong}`);
        //if (baiLam.khoaTraLoi) {
        //    thongBao.khoaTraLoi();
        //    e.preventDefault();
        //}
    }
    /**
     * kéo vào một vùng thả hợp lệ.
     * @param {any} e
     */
    #onDragEnter(e) {
        //log.write("Ghép nối - Kéo vào vùng hợp lệ")
        //log.write(e);
        if (e.target !== this.#srcElement) {
            e.target.classList.add("hover");
            this.#toElement = e.toElement;
            if (e.toElement.classList.contains('textDapAn')) {
                //log.write('Lấy cha');
                this.#toElement = e.toElement.parentElement;
            }
            this.#toDong = this.#toElement.dataset.vitriDong;
            this.#toElementAtB = document.getElementById(`dapAn-cot-b_${this.#currentQuizId}_${this.#toDong}`);
        }
    }
    /**Rời khỏi phần tử hợp lệ*/
    #onDragLeave(e) {
        //log.write("Ghép nối - Rời khỏi vùng hợp lệ");
        //log.write(e);
        e.srcElement.classList.remove("hover");
    }
    /**Kết thúc thao tác kéo*/
    #onDragEnd(e) {
        //log.write('Ghép nối - Kết thúc');
        //log.write(e);
        //e.preventDefault();
        if (e.toElement) {
            if (e.toElement.classList.contains('cot-b')) this.#toElement = document.getElementById(`dapAn-cot-a_${this.#currentQuizId}_${this.#toDong}`);
            this._swapDapAn();
            this._setCSSClas();
            this._addEventDBClick(this.#toElement, this.#toElementAtB);
            this._luuDapAn();
        }
    }
    /**
     * Xử lý sự kiện click trên các phần tử mà không dùng kéo thả
     * @param {any} e
     */
    #handleClick(e) {
        e.stopPropagation();
        //log.write('Ghép nối - Click: ' + e.target);
        var target = e.target;
        if (this.#currentSelect != null && this.#currentSelect == target) {
            this.#currentSelect = null;
            this.#selectedCotA = null;
            this.#selectedCotB = null;
            if (target.classList.contains('textDapAn')) e.target.parentElement.classList.remove("selected");
            else e.target.classList.remove("selected");
            return;
        }
        this.#currentSelect = target;
        if (target.classList.contains('textDapAn')) {
            target = target.parentElement;
        };
        if (target.classList.contains('cot-a')) {
            if (this.#selectedCotA)
                this.#selectedCotA.classList.remove("selected");
            this.#selectedCotA = target;
            this.#selectedCotA.classList.add("selected");
        }
        if (target.classList.contains('cot-b')) {
            if (this.#selectedCotB)
                this.#selectedCotB.classList.remove("selected");
            this.#selectedCotB = target;
            this.#selectedCotB.classList.add("selected");
        }
        if (this.#selectedCotA && this.#selectedCotB) {
            //log.write('Ghép nối - Click: ' + target.innerText);
            //log.write(this.#selectedCotA);
            //log.write(this.#selectedCotB);
            var e = { srcElement: this.#selectedCotB, toElement: this.#selectedCotA, target: this.#selectedCotA };
            this.#onDragStart(e);
            this.#onDragEnter(e);
            this.#onDragEnd(e);
            this.#selectedCotA.classList.remove("selected");
            this.#selectedCotB.classList.remove("selected");
            this.#selectedCotA = null;
            this.#selectedCotB = null;
        }
       
        //this.#ghepNoi_clickObject.push(target);
    }
    _swapDapAn() {
        if (this.#toElementAtB) {
            this.#srcElement.innerHTML = this.#toElementAtB.innerHTML;
            this.#toElementAtB.innerHTML = this.#srcInnerHTML;
        }
    }
    _luuDapAn() {
        this.$dapAnHocSinhChon.value = $(`#ghepNoi_${this.#currentQuizId}.dong`).map((index, dong) => {
            return $(dong.children).map((i, dapan) => {
                var v = dapan.firstElementChild.innerText;
                if (/(connected)/.test(dapan.classList.value)) {
                    return v;
                }
                else return null;
            }).toArray().join('╥');
        }).toArray().join('ß');
        if (this.$dapAnHocSinhChon.value == "" || this.$dapAnHocSinhChon.value =="ßßß") {
            this.$dapAnHocSinhChon.value = _chuaTraLoi;
        }
        log.write('Ghép nối - Bắt đầu lưu trả lời');
        baiLam.luuTraLoi($(`#chiTietBangDiemId_${this.#currentQuizId}`).val(), this.$dapAnHocSinhChon.value);
        btn.addClass("traloi");
        log.write(this.$dapAnHocSinhChon.value);
    }
    _setCSSClas() {
        this.#srcElement.classList.remove("connected", "hover", "selected");
        this.#srcElementAtA.classList.remove("connected","hover","selected");
        if (this.#toElement)
            this.#toElement.classList.add("connected");
        if (this.#toElementAtB)
            this.#toElementAtB.classList.add("connected");
    }
    _addEventDBClick(toElement, toElementAtB) {
        if (toElement && toElementAtB) {
            const handleDoubleClick = (event) => {
                //log.write('Bỏ ghép nối: ' + event.currentTarget.innerText);

                if (toElement) {
                    toElement.classList.remove("connected", "hover", "selected");
                    toElement.removeEventListener("dblclick", handleDoubleClick);
                }
                if (toElementAtB) {
                    toElementAtB.classList.remove("connected", "hover", "selected");
                    toElementAtB.removeEventListener("dblclick", handleDoubleClick);
                }
                this.#selectedCotA = null;
                this.#selectedCotB = null;
                this._luuDapAn();
            }
            toElement.addEventListener("dblclick", handleDoubleClick);
            toElementAtB.addEventListener("dblclick", handleDoubleClick);
        }
    }
}
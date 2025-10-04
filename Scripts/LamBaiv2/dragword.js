let _blank = '{blank}';
let isMobile= false;
function initDragWord(cauHoiId) {
    if (/Mobi/.test(navigator.userAgent) || /Mobile/.test(navigator.userAgent)) isMobile = true; else isMobile = false
    if (!isMobile) {
        addSpan(cauHoiId);
        makeDraggable(cauHoiId);
        makeDropZone(cauHoiId);
        initResizeEvent(cauHoiId);
    }
}

function addSpan(quizId) {
    var newText = "";
    var strNoiDung = $(`#question_${quizId}`).text();
    var parts = strNoiDung.split(_blank);
    for (var i = 0; i < parts.length; i++) {
        if (i > 0) {//sửa chữa dropzone-answer-id với id là id câu hỏi và b
            newText += `<span class="dropzone dropzone-answer-${quizId}" id="traloi${i}-${quizId}" data-dragElement="" data-answer=""></span>`;
        }
        newText += parts[i];
    }
    var elQuestion = document.getElementById(`question_${quizId}`);
    elQuestion.innerHTML = newText;
}
function makeDraggable(quizId) {

    $(`.draggable-word_${quizId}`).draggable({
        revert: true,
        appendTo: `.dropzone-answer-${quizId}`,//Kéo thả được thêm vào cho class .dropzone
        //containment: "parent",//Cấu hình giới hạn chỉ có thể kéo trong khu vực
        snap: true,
        snapMode: "inner",
        snapTolerance: 3,
        addClasses: true,//Chỗ này phải là true mới dùng được classes
        classes: { //Thêm một class mới cho toàn bộ những ui-draggable (ui-draggable sẽ được tự động thêm vào cho mỗi phần tử draggable
            "ui-draggable": "customDraggable btn btn-outline-primary"
        },
        start: function (event, dragEl) {
            dragStart(dragEl,event);
            $(btn).addClass("traloi");//Thêm class trả lời cho btn hiện tại
        }
    });
}
function dragStart(dragEl,e) {
    //Lưu trữ giá trị vị trí cũ
    if (e) {
        if (!allow_lambai) {
            e.preventDefault();
            khoaTraLoi();
        }
    }
    if (dragEl.helper) {
        $("#" + dragEl.helper[0].id ).data({
            "top": $("#" + dragEl.helper[0].id).css('top')
            , "left": $("#" + dragEl.helper[0].id).css('left')
        });
    } else {
        $("#" + dragEl.id).data({
            "top": $("#" + dragEl.id).css('top')
            , "left": $("#" + dragEl.id).css('left')
        });
    }
}
function makeDropZone(quizId) {
    $(`.dropzone-answer-${quizId}`).droppable({
        greedy: true,
        hoverClass: "drop-hover",
        tolerance: "touch",
        drop: function (event, dragEl) {
            onDrop(dragEl, quizId, this);
        }
    });
}
function onDrop(dragEl, quizId, dropzone) {
    if(!isMobile)
        if (typeof dragEl.draggable === 'object') {
            if (dragEl.draggable.data("hasdrop") != true) {
                dragEl.draggable.data("hasdrop", true);
                dragEl.draggable.draggable("option", "revert", false);
                dragEl.draggable.draggable("disable");
                ganGiaTri(quizId, dragEl.draggable[0], dropzone);
                dieuChinhSize(quizId, dragEl.draggable, $(dropzone));
            }
        } else {
            if (dragEl.dataset.hasdrop != true) {
                dragEl.dataset.hasdrop= true;
                dragEl.draggable = true;
                $(dragEl).draggable("option", "revert", false);
                $(dragEl).draggable("disable");
                ganGiaTri(null, dragEl, dropzone);
                dieuChinhSize(quizId, $(dragEl), $(dropzone));
            }
        }
}
function ganGiaTri(quizId, drag, drop) {
    var element = drop.dataset.dragelement;
    var $element;
    if (element != "") {//khác rỗng có nghĩa là đã có 1 phần tử được đưa vào trong trả lời
        $element = $("#" + element);
        veChoCu($($element));
    }
    drop.dataset.dragelement = drag.id;//gán lại giá trị mới
    drop.dataset.answer = drag.textContent;
    if(quizId!=null)setNoiDungTraLoi(quizId);
}
function veChoCu(fromEl) {
    $(fromEl).draggable("option", "revert", true);
    $(fromEl).draggable("enable");
    $(fromEl).data("hasdrop", false);
    fromEl.position({
        of: $(fromEl),
        using: function (pos) {
            $(this).animate({
                left: fromEl.data("left"),
                top: fromEl.data("top"),
            }, "fast");
        }
    });
}
//Xử lý canh giữ element kéo (đối tượng được kéo) vào element thả (thùng chứa)
function dieuChinhSize(quizId, $drag, $drop, move) {
    $drag.position({
        my: "left",
        at: "left",
        of: $drop,
        using: function (pos) {
            $(this).animate({
                left: pos.left,
                top: pos.top
            }, "fast");
        }
    });

    var allElement = document.getElementsByClassName(`dropzone-answer-${quizId}`);
    var elementHasAnwers = Array.from(allElement)
        //.filter(el => el.dataset.dragelement != "")
        .map((el, idx) => el.dataset.dragelement + '╥' + idx)
        .join('ß');

    var objSize = document.getElementById($drag.prop("id"));
    var objSizeWidth = objSize.offsetWidth;
    var objSizeHeight = objSize.offsetHeight;
    var widthGap = objSizeWidth - parseInt($drop.css("Width").replace("px", ""));//Chênh lệch giữa width của drag và drop

    //$drop.animate({
    //    width: objSizeWidth,
    //    height: objSizeHeight,
    //}, "fast", function () { $(`#${$drop.prop("id")}`).trigger("resize", [widthGap, elementHasAnwers]) });

}
function setNoiDungTraLoi(quizId) {
    var tralois = document.getElementsByClassName(`dropzone-answer-${quizId}`);
    var noiDung = Array.from(tralois)
        .filter(el => el.dataset.answer != null)
        .map(el => el.dataset.answer||"0")
        .join('ß');
    btn.addClass("traloi");
    setNoiDungTraLoi_mobile(quizId, noiDung);
}
function getSelectTraLoi(quizId) {
    return $(`select[name='select-dragword-${quizId}']`).map((index, select) => {
        return select.value;
    }).toArray().join('ß');
}
function setNoiDungTraLoi_mobile(quizId,noiDung) {
    $(`#TraLoiCuaHocSinh_${quizId}`).val(noiDung);
    changeNoiDungTraLoi_(quizId, noiDung);
}
function dragwordOnChange(e) {
    var $e = $(e);
    var quizId = $e.attr("quizId");
    var noiDung = getSelectTraLoi(quizId);
    setNoiDungTraLoi_mobile(quizId,noiDung);
    btn.addClass("traloi");
}
function setPreDragWord(allSelects, lastValues, quizId) {
    if (lastValues != _chuaTraLoi) {
        if (isMobile)
            $.each(allSelects, (index, opt) => {
                var value = lastValues.split('ß');
                opt.value = value[index];
            });
        listLastValues.push({ key: quizId, value: lastValues, daPhucHoi:false });
    }
}
function initResizeEvent(quizId) {
    // Theo dõi sự kiện thay đổi chiều rộng của traloi2-id
    $(`#traloi3-${quizId}`).on("resize", function (e, customData, elementHasAnwers) {
        var els = Array.from(elementHasAnwers.split('ß')).forEach(function (el) {
            // Đặt giá trị left của el bằng với chiều rộng mới
            var e = el.split('╥')[0], id = el.split('╥')[1];
            if (parseInt(id) >= 3 && e != "") {
                var wLeft = parseInt($(`#${e}`).css('left').replace("px", ""));
                $(`#${e}`).css('left', wLeft + customData + 'px');
            }
        });
    });
    // Theo dõi sự kiện thay đổi chiều rộng của traloi2-id
    $(`#traloi2-${quizId}`).on("resize", function (e, customData, elementHasAnwers) {
        var els = Array.from(elementHasAnwers.split('ß')).forEach(function (el) {
            // Đặt giá trị left của el bằng với chiều rộng mới
            var e = el.split('╥')[0], id = el.split('╥')[1];
            if (parseInt(id) >= 2 && e != "") {
                var wLeft = parseInt($(`#${e}`).css('left').replace("px", ""));
                $(`#${e}`).css('left', wLeft + customData + 'px');
            }
        });
    });
    // Theo dõi sự kiện thay đổi chiều rộng của traloi1-id
    $(`#traloi1-${quizId}`).on("resize", function (e, customData, elementHasAnwers) {
        var els = Array.from(elementHasAnwers.split('ß')).forEach(function (el) {
            // Đặt giá trị left của el bằng với chiều rộng mới
            var e = el.split('╥')[0], id = el.split('╥')[1];
            if (parseInt(id) >= 1 && e != "") {
                var wLeft = parseInt($(`#${e}`).css('left').replace("px", ""));
                $(`#${e}`).css('left', wLeft + customData + 'px');
            }
        });
    });
}

var listLastValues = [];

myCarousel = document.getElementById('slideChiTietCauHoi');
carouselInstance = bootstrap.Carousel.getInstance(myCarousel);

myCarousel.addEventListener('slid.bs.carousel', function (e) {
    var quizId = e.relatedTarget.dataset.id;
    var quiztype = e.relatedTarget.dataset.quiztype;

    if (quiztype == quizType.DragWord) {
        var lastValues = listLastValues.find(item => item.key == quizId);
        if (lastValues) {
            if (!lastValues.daPhucHoi) {
                var values = lastValues.value;
                var allDraggableWords = $(`div[name='luachon-${quizId}']`);
                $.each(allDraggableWords, (index, word) => {
                    $.each(values.split('ß'), (i, answer) => {
                        if (answer == word.textContent) {
                            dragStart(word);
                            onDrop(word, quizId, document.getElementById(`traloi${i + 1}-${quizId}`));
                        }
                    });
                })
                lastValues.daPhucHoi = true;
            }
        }
    }
})
function disableDragWord() {
    // Lấy danh sách các phần tử có cùng một lớp (class)
    $('.mobile select').prop("disabled", true);
    if (!isMobile) {
        document.querySelectorAll('.draggable-word').forEach(function (element) {
            $(`#${element.id}`).draggable("disable");
        });
    }

}
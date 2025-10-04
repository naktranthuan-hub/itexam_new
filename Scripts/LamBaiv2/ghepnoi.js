var e, srcTarget, old_desTarget, desTarget, elementMove, ghepNoiQuizID, ghepNoiDongSrc, ghepNoiDongDes, containerDes, containerSrc;
var ghepNoi_clickObject = [];
function onClick_CotB(e) {
    if (!allow_lambai) {
        khoaTraLoi();
        return;
    }
    var index = ghepNoi_clickObject.findIndex(obj => obj.quizId === e.dataset.quizid);
    if (index !== -1) {
        var gn_object = ghepNoi_clickObject[index];
        gn_object.elementB = e;
        gn_object.elemntAoB = document.getElementById(e.id.replace("cot-b", "cot-a"));
    }
    else {
        console.log(`dapAn-cot-a-_${e.dataset.quizid}_${e.dataset.vitriDong}`);
        ghepNoi_clickObject.push({
            quizId: e.dataset.quizid,
            elementA: "",
            elementBoA: "",
            elementB: e,
            elemntAoB: document.getElementById(`dapAn-cot-a_${e.dataset.quizid}_${e.dataset.vitriDong}`)
        });
    }
}
function onClick_CotA(e) {
    var quizId = e.dataset.quizid;
    var index = ghepNoi_clickObject.findIndex(obj => obj.quizId === quizId);

    // If the object with targetQuizId is found, update its elementB
    if (index !== -1) {
        var gn_object = ghepNoi_clickObject[index];
        gn_object.elementA = e;
        gn_object.elementBoA = e.nextElementSibling.firstElementChild;

        addClassConnected(gn_object.elementBoA);
        addClassConnected(gn_object.elementA);

        changeValue(gn_object);
        changeProperties(gn_object);
        setDapAn(gn_object.quizId, getNoiDungTraLoi(gn_object.quizId));
        $(btn).addClass("traloi");
        ghepNoi_clickObject.splice(index, 1);
    }
}
function changeValue(ob) {
    var daMoi = ob.elementB.attributes.value.value, daCu = ob.elementBoA.firstElementChild.innerText;

    ob.elementBoA.attributes.value.value = daMoi;
    ob.elementBoA.firstElementChild.innerText = daMoi;

    ob.elementB.attributes.value.value = daCu;
    ob.elementB.firstElementChild.innerText = daCu;
}
function changeProperties(ob) {
    ob.elementBoA.dataset.connectWith = ob.elementA.id;
    if (ob.elementB != ob.elementBoA) {
        ob.elementB.dataset.connectWith = "";//reset connectWith

        ob.elementB.classList.remove("connected");//reset css
        ob.elemntAoB.classList.remove("connected");
    }
}
function ghepNoiOnDragStart(e) {
    srcTarget = e.srcElement;
    ghepNoiQuizID = srcTarget.dataset.quizid;
    ghepNoiDongSrc = srcTarget.dataset.vitriDong;
    if (allow_lambai == false) {
        khoaTraLoi();
        e.cancelable = true;
        e.preventDefault();
    }
}
function ghepNoiOnDragOver(e) {
    e.preventDefault();
    if (e.target !== srcTarget) {
        e.target.classList.add("hover");
    }
}
function ghepNoiOnDragLeave(element) {
    element.classList.remove("hover");
}
function ghepNoiOnDrop(e) {
    e.preventDefault();
    desTarget = e.toElement;
    ghepNoiDongDes = desTarget.dataset.vitriDong;

    containerDes = $(`#ghepNoi_${ghepNoiQuizID}.${ghepNoiDongDes} .cot-b-container`);
    containerSrc = $(`#ghepNoi_${ghepNoiQuizID}.${ghepNoiDongSrc} .cot-b-container`);
    //Lấy element cot-b chuẩn bị mang đi
    elementMove = $(`#ghepNoi_${ghepNoiQuizID}.${ghepNoiDongDes} .cot-b-container .cot-b`);

    containerSrc.append(elementMove);
    containerDes.append(srcTarget);



    addClassConnected(srcTarget);
    addClassConnected(desTarget);

    removeClassConnected(elementMove[0]);

    if (desTarget.dataset.vitriDong != srcTarget.dataset.vitriDong) {
        if (srcTarget.dataset.connectWith != "") {
            document.getElementById(srcTarget.dataset.connectWith).classList.remove("connected");
            document.getElementById(srcTarget.dataset.connectWith).classList.remove("hover");
        }
    }
    changeViTriDong(srcTarget, ghepNoiDongDes, desTarget.id);
    changeViTriDong(elementMove[0], ghepNoiDongSrc);
    //Gán đáp an của học sinh
    var da = getNoiDungTraLoi(ghepNoiQuizID);
    $(`#TraLoiCuaHocSinh_${ghepNoiQuizID}`).val(da);
    changeNoiDungTraLoi_(ghepNoiQuizID, da);
    $(btn).addClass("traloi");
}
function addClassConnected(element) {
    element.classList.add("connected");
}
function removeClassConnected(element) {
    if (element.classList.value != srcTarget.classList.value) {
        element.classList.remove("connected");
        element.dataset.connectWith = "";
    }

}
function changeViTriDong(element,dong,connectWith) {
    element.dataset.vitriDong = dong;
    if (connectWith)
        element.dataset.connectWith = connectWith;
}
function setDapAn(quizId,noiDung) {
    changeNoiDungTraLoi_(quizId, noiDung);
}
function getNoiDungTraLoi(quizId) {
    return $(`#ghepNoi_${quizId}.dong`).map((index, dong) => {
        return $(dong.children).map((i, dapan) => {
            
            if (/cot-b-container/.test(dapan.classList.value))
                dapan = dapan.firstElementChild;
            var v = dapan.attributes.value.value;
            if (/(connected|cot-a)/.test(dapan.classList.value)) {
                return v;
            }
            else return _chuaTraLoi;
        }).toArray().join('╥');
    }).toArray().join('ß');
}
function setPreGhepNoi(allopts, lastValues, cauHoiID) {
    if (lastValues != _chuaTraLoi) {
        var daMoi,daCu;
        lastValues.split("ß").forEach((dv, di) => {
            daMoi = dv.split('╥')[1];
            if (daMoi != _chuaTraLoi) {
                var daCotB = document.getElementById(`dapAn-cot-b_${cauHoiID}_dong_${di + 1}`);
                var daCotA = document.getElementById(`dapAn-cot-a_${cauHoiID}_dong_${di + 1}`);
                //Gán thuộc tính connectWith
                daCotB.dataset.connectWith = `dapAn-cot-a_${cauHoiID}_dong_${di + 1}`;

                //Gán class connected
                daCotB.classList.add("connected");
                daCotA.classList.add("connected");

                //Xử lý gán lại giá trị value và hiển thị
                daCu = daCotB.innerText;
                daCotB.firstElementChild.innerText = daMoi;
                daCotB.attributes.value.value = daMoi;

                //Gán lại đáp án sau khi thay đổi
                Array.from(allopts).forEach((v, i) => {
                    if (v.attributes.value.value == daMoi) {
                        v.attributes.value.value = daCu;
                        v.firstElementChild.innerText = daCu;
                    }
                })
                daCotB.firstElementChild.innerText = daMoi;
                daCotB.attributes.value.value = daMoi;
            }
        })
    }
}
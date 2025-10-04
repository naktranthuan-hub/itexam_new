const debounce = (func, wait) => {
    let timeout;

    return function executedFunction(...args) {
        const later = () => {
            clearTimeout(timeout);
            func(...args);
        };

        clearTimeout(timeout);
        timeout = setTimeout(later, wait);
    };
};
$(function () {
    const gameHub = $.connection.gameHub;
    let roomId = null;

    // State Management
    const gameState = {
        currentPlayer: null,
        isMyTurn: false,
        timer: null,

        pauseTimer() {
            if (this.timer) {
                clearInterval(this.timer);
                this.timer = null;
                // Lưu thời gian còn lại
                this.currentTime = parseInt($('.input-container').attr('data-timer')) || 0;
            }
        },

        resumeTimer() {
            if (this.currentTime > 0) {
                this.startTimer(this.currentTime);
            } else {
                this.handleTimeout();
            }
        },

        startTimer(time=10) {
            this.stopTimer();
            this.currentTime = time;

            $('.input-container').attr('data-timer', this.currentTime);
            this.updateTimerColor(this.currentTime);

            this.timer = setInterval(() => {
                this.currentTime--;
                $('.input-container').attr('data-timer', this.currentTime);
                this.updateTimerColor(this.currentTime);

                if (this.currentTime <= 0) {
                    this.handleTimeout();
                }
            }, 1000);
        },

        stopTimer() {
            if (this.timer) {
                clearInterval(this.timer);
                this.timer = null;
            }
            $('.input-container').attr('data-timer', '⏎');
            document.documentElement.style.setProperty('--timer-color', '#28a745');
        },

        updateTimerColor(timeLeft) {
            const colors = {
                10: '#28a745',
                9: '#28a745',
                8: '#ffc107',
                7: '#fd7e14',
                6: '#dc3545',
                5: '#28a745',
                4: '#28a745',
                3: '#ffc107',
                2: '#fd7e14',
                1: '#dc3545'
            };
            document.documentElement.style.setProperty('--timer-color', colors[timeLeft] || '#dc3545');
        },

        handleTimeout() {
            this.stopTimer();
            showNotification("Hết thời gian! Bạn đã thua.", "error");
            gameHub.server.endGame(roomId);  // Gửi từ rỗng để server xử lý thua
        },

        setPlayer(name) {
            this.currentPlayer = name;
        },

        getCurrentPlayer() {
            return this.currentPlayer;
        },

        setTurn(isMyTurn) {
            this.isMyTurn = isMyTurn;
            this.updateUI();
            if (isMyTurn) {
                this.startTimer();
            } else {
                this.stopTimer();
            }
        },
        submitWord() {
            const wordInput = $("#word");
            const word = wordInput.val().trim();

            if (!this.isMyTurn) {
                showNotification("Chưa đến lượt của bạn!", "warning");
                return;
            }

            if (!word) {
                showNotification("Vui lòng nhập từ!", "warning");
                wordInput.focus();
                return;
            }

            if (roomId) {
                this.pauseTimer();
                gameHub.server.submitWord(roomId, word);
                wordInput
                    .val('')
                    .focus();
                showLoadingIndicator();
            }
        },

        updateUI() {
            const wordInput = $("#word");
            const container = $('.input-container');
            const loading = $("#loading");
            if (this.isMyTurn) {
                wordInput
                    .prop("disabled", false)
                    .focus()
                    .attr("placeholder", "Đến lượt bạn, hãy nhập từ...");
                container.addClass('my-turn');
                loading.hide();
            } else {
                wordInput
                    .prop("disabled", true)
                    .attr("placeholder", "Chờ đến lượt của bạn...")
                    .val('');
                container.removeClass('my-turn');
                loading.show();
            }
        },

        cache() {
            sessionStorage.setItem('gameState', JSON.stringify({
                currentPlayer: this.currentPlayer,
                isMyTurn: this.isMyTurn,
                roomId: roomId
            }));
        },
        reset() {
            $("#game").hide();
            $("#acceptedWords").empty();
            $("#currentWord").text("");
            //$("#turnInfo").text("");
            $("#loading").hide();
            roomId = null;
            sessionStorage.removeItem('gameState');
        },
        restore() {
            //const cached = sessionStorage.getItem('gameState');
            //if (cached) {
            //    const state = JSON.parse(cached);
            //    this.currentPlayer = state.currentPlayer;
            //    this.isMyTurn = state.isMyTurn;
            //    roomId = state.roomId;
            //    this.updateUI();
            //    return true;
            //}
            return false;
        },
    };

    // Game Events
    gameHub.client.startGame = function (message, assignedRoomId, startWord, gamePoint) {
        $("#status").text(message);
        $("#game").show();
        roomId = assignedRoomId;
        $("#currentWord").text(startWord);
        $("#acceptedWords").empty().append(`<li>${startWord}</li>`);

        //Gán lại điểm số
        $("#point").text(gamePoint);
        // Xác định lượt đầu tiên
        gameHub.server.whoIsFirst(roomId, gameState.getCurrentPlayer());
        gameState.cache();
    };

    gameHub.client.newGameStarted = () => {
        $("#acceptedWords").empty();
        $("#turnInfo").text("Game mới đã bắt đầu!");
        $("#word").val('');
        gameState.cache();
    };

    gameHub.client.playerLeft = (message) => {
        showNotification(message, 'warning');

        gameState.stopTimer();
        gameState.reset();
    };

    gameHub.client.showMessage = (message) => {
        showNotification(message, 'warning');
        // Tiếp tục timer nếu từ không hợp lệ
        if (gameState.isMyTurn) {
            gameState.resumeTimer();
        }
    };
    gameHub.client.waiting = (message) => {
        $("#status").text(message);
        $("#game").hide();
        $("#loading").show();
    };

    gameHub.client.isFirstPlayer = function (isFirst) {
        gameState.setTurn(isFirst);
        gameState.cache();
    };

    gameHub.client.wordAccepted = function (word, nextPlayer) {
        //$("#turnInfo").text(`Lượt của: ${nextPlayer}`);
        $("#acceptedWords").append(`<li>${word}</li>`);
        $("#currentWord").text(word);

        gameState.setTurn(nextPlayer === gameState.getCurrentPlayer());
        gameState.cache();
    };
    // Thêm xử lý khi component unmount hoặc cleanup
    $(window).on('beforeunload', function () {
        gameState.stopTimer();
    });

    // Connection Management
    const initializeGame = async () => {
        try {
            const data = await $.ajax({
                url: "Game/GetAccoutInfo",
                method: "GET"
            });
            gameState.setPlayer(data.user.Id+'-'+data.user.HoTen);
            gameHub.server.connect(data.user.Id + '-' + data.user.HoTen);
            $("#point").text(data.gamePoint);
        } catch (err) {
            showNotification("Không thể lấy thông tin người chơi!", 'error');
        }
    };

    // Khởi tạo kết nối
    $.connection.hub.start()
        .done(() => {
            if (!gameState.restore()) {
                initializeGame();
            }
        })
        .fail(() => {
            showNotification("Không thể kết nối tới server!", 'error');
        });
    // Connection handling
    $.connection.hub.disconnected(() => {
        $("#status").text("Mất kết nối với máy chủ!");
        $("#loading").show();
        gameState.reset();
        gamestate.stopTimer();

        //Xử lý khi thoát khỏi game


        //if (reconnectAttempts < MAX_RECONNECT_ATTEMPTS) {
        //    setTimeout(() => {
        //        reconnectAttempts++;
        //        $.connection.hub.start()
        //            .done(() => {
        //                reconnectAttempts = 0;
        //                initializeGame(); // Luôn khởi tạo game mới khi reconnect
        //                $("#loading").hide();
        //            })
        //            .fail(() => {
        //                showNotification("Không thể kết nối lại, vui lòng tải lại trang!", 'error');
        //            });
        //    }, 5000 * Math.pow(2, reconnectAttempts));
        //} else {
        //    showNotification("Không thể kết nối lại sau nhiều lần thử, vui lòng tải lại trang!", 'error');
        //}
    });

    // Input handling
    $("#word")
        .on('keypress', function (e) {
            if (e.which === 13) {
                e.preventDefault();
                gameState.submitWord();
            }
        })
        .on('input', function () {
            $(this).val($(this).val().toLowerCase());
        });

    // UI Helpers
    function showNotification(message, type = 'info') {
        const notification = $("<div>")
            .addClass(`notification ${type}`)
            .text(message)
            .appendTo("body");

        setTimeout(() => {
            notification.fadeOut(500, function () {
                $(this).remove();
            });
        }, 3000);
    }
    
    function showLoadingIndicator() {
        const indicator = $("<div>").addClass("loading-indicator");
        $(".input-container").append(indicator);
        setTimeout(() => indicator.remove(), 1000);
    }
});
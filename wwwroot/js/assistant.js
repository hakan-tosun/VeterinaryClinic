// @ts-nocheck

$(function () {

    const panel = $("#assistantPanel");
    const toggle = $("#assistantToggle");
    const form = $("#assistantForm");
    const input = $("#assistantInput");
    const messages = $("#assistantMessages");

    let isBusy = false;

    // Asistan sayfada bulunmuyorsa işlem yapma.
    if (form.length === 0) {
        return;
    }

    // Sohbet ekranını aç veya kapat.
    toggle.on("click", function () {
        const isHidden = panel.prop("hidden");

        panel.prop("hidden", !isHidden);
        toggle.attr("aria-expanded", isHidden);

        if (isHidden) {
            input.trigger("focus");
            scrollToBottom();
        }
    });

    $("#assistantClose").on("click", function () {
        panel.prop("hidden", true);
        toggle.attr("aria-expanded", "false");
    });

    // Sohbet penceresini büyüt veya küçült.
    $("#assistantExpand").on("click", function () {

        panel.toggleClass("assistant-expanded");

        const expanded =
            panel.hasClass("assistant-expanded");

        const label = expanded
            ? "Pencereyi küçült"
            : "Pencereyi büyüt";

        $(this)
            .empty()
            .append(
                $("<i>").attr(
                    "data-lucide",
                    expanded ? "minimize-2" : "maximize-2"
                )
            )
            .attr("title", label)
            .attr("aria-label", label)
            .attr("aria-pressed", expanded);

        if (typeof lucide !== "undefined") {
            lucide.createIcons();
        }

        scrollToBottom();
    });

    // Sohbet ekranını en alta kaydır.
    function scrollToBottom() {
        messages.scrollTop(messages[0].scrollHeight);
    }

    // Asistan mesajlarını güvenli biçimde formatla.
    function formatAssistantMessage(element, text) {

        const lines = String(text).split(/\r?\n/);

        lines.forEach(function (line, index) {

            if (index > 0) {
                element.append($("<br>"));
            }

            // Liste işaretlerini düzenle.
            line = line.replace(/^\s*[-*]\s+/, "• ");

            // Markdown başlıklarını kalın metne dönüştür.
            line = line.replace(/^#{1,6}\s+(.+)$/, "**$1**");

            const parts = line.split(/(\*\*[^*]+\*\*|\*[^*]+\*)/g);

            parts.forEach(function (part) {

                if (part.startsWith("**") &&
                    part.endsWith("**") &&
                    part.length > 4) {

                    element.append(
                        $("<strong>").text(part.slice(2, -2))
                    );
                }
                else if (part.startsWith("*") &&
                    part.endsWith("*") &&
                    part.length > 2) {

                    element.append(
                        $("<em>").text(part.slice(1, -1))
                    );
                }
                else {
                    element.append(
                        document.createTextNode(part)
                    );
                }
            });
        });
    }

    // Yeni mesajı sohbet ekranına ekle.
    function addMessage(text, role) {

        const message = $("<div>")
            .addClass("assistant-message")
            .addClass(
                role === "user"
                    ? "assistant-user"
                    : "assistant-bot"
            );

        if (role === "user") {
            message.text(text);
        }
        else {
            formatAssistantMessage(message, text);
        }

        messages.append(message);

        scrollToBottom();

        return message;
    }

    // Müsait randevu saatlerini buton olarak göster.
    function addAvailableSlots(slots) {

        if (!Array.isArray(slots) || slots.length === 0) {
            return;
        }

        const container = $("<div>")
            .addClass("assistant-slots");

        const groups = {};

        slots.forEach(function (slot) {

            const date = slot.startTime.substring(0, 10);

            const key = date + "_" + slot.veterinarianId;

            if (!groups[key]) {
                groups[key] = [];
            }

            groups[key].push(slot);
        });

        Object.values(groups).forEach(function (group) {

            const title = $("<div>")
                .addClass("assistant-slot-title")
                .text(
                    group[0].veterinarianName + " - " +
                    group[0].startTime.substring(0, 10)
                        .split("-").reverse().join(".")
                );

            container.append(title);

            const grid = $("<div>")
                .addClass("assistant-slot-grid");

            group.forEach(function (slot) {

                const startTime = slot.startTime.substring(11, 16);
                const endTime = slot.endTime.substring(11, 16);

                const button = $("<button>")
                    .attr("type", "button")
                    .addClass("assistant-slot-button")
                    .text(startTime)
                    .attr("title", startTime + " - " + endTime);

                button.on("click", function () {

                    if (isBusy) {
                        return;
                    }

                    messages.find(".assistant-slot-button")
                        .removeClass("selected");

                    button.addClass("selected");

                    const date = slot.startTime.substring(0, 10);

                    input.val(
                        date + " tarihinde saat " + startTime +
                        " için " + slot.veterinarianName +
                        " adlı veterineri seçiyorum. " +
                        "Randevu bilgilerimi onay için hazırla."
                    );

                    input.trigger("focus");
                });

                grid.append(button);
            });

            container.append(grid);
        });

        messages.append(container);

        scrollToBottom();
    }

    // İşlem sırasında butonları devre dışı bırak.
    function setBusy(value) {
        isBusy = value;

        $("#assistantSend").prop("disabled", value);
        $("#assistantClear").prop("disabled", value);

        messages.find(".assistant-slot-button")
            .prop("disabled", value);

        input.prop("disabled", value);
    }

    // Kullanıcının mesajını gönder.
    form.on("submit", function (event) {

        event.preventDefault();

        if (isBusy) {
            return;
        }

        const message = input.val().trim();

        if (!message) {
            return;
        }

        addMessage(message, "user");

        input.val("");

        const loadingMessage = $("<div>")
            .addClass(
                "assistant-message assistant-bot assistant-loading"
            )
            .attr("aria-label", "Yanıt hazırlanıyor")
            .append($("<span>"))
            .append($("<span>"))
            .append($("<span>"));

        messages.append(loadingMessage);

        scrollToBottom();

        setBusy(true);

        $.ajax({
            url: form.attr("action"),
            type: "POST",
            data: {
                message: message,
                __RequestVerificationToken:
                    form.find(
                        'input[name="__RequestVerificationToken"]'
                    ).val()
            },

            success: function (response) {

                loadingMessage.remove();

                if (Array.isArray(response.availableSlots) &&
                    response.availableSlots.length > 0) {

                    addMessage(
                        "Aşağıdaki müsait saatlerden birini seçebilirsiniz.",
                        "bot"
                    );

                    addAvailableSlots(response.availableSlots);
                }
                else {
                    addMessage(
                        response.message ||
                        "Asistan yanıt oluşturamadı.",
                        "bot"
                    );
                }
            },

            error: function (xhr) {

                loadingMessage.remove();

                addMessage(
                    xhr.responseJSON?.message ||
                    "Bir hata oluştu. Lütfen tekrar deneyiniz.",
                    "bot"
                );
            },

            complete: function () {
                setBusy(false);
                input.trigger("focus");
            }
        });
    });

    // Konuşma geçmişini temizle.
    $("#assistantClear").on("click", function () {

        if (isBusy) {
            return;
        }

        if (!confirm("Sohbet geçmişi temizlensin mi?")) {
            return;
        }

        setBusy(true);

        $.ajax({
            url: form.attr("data-clear-url"),
            type: "POST",
            data: {
                __RequestVerificationToken:
                    form.find(
                        'input[name="__RequestVerificationToken"]'
                    ).val()
            },

            success: function () {

                messages.empty();

                addMessage(
                    "Merhaba! Aşı takvimi ve randevu " +
                    "işlemlerinizde size yardımcı olabilirim.",
                    "bot"
                );
            },

            error: function () {
                addMessage(
                    "Sohbet geçmişi temizlenemedi.",
                    "bot"
                );
            },

            complete: function () {
                setBusy(false);
                input.trigger("focus");
            }
        });
    });
});
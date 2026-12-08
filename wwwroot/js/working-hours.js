// @ts-nocheck

$('form[action$="/WorkingHours"]').on("submit", function (event) {

    let isValid = true;

    $(this).find("tbody tr").each(function () {

        const opening = $(this).find('input[name$=".OpeningTime"]');
        const closing = $(this).find('input[name$=".ClosingTime"]');
        const isClosed = $(this).find('input[type="checkbox"]').is(":checked");

        const error = $(this).find(".time-error");

        error.text("");

        if (!isClosed && opening.val() >= closing.val()) {

            error.text("Kapanış saati açılış saatinden sonra olmalıdır.");

            isValid = false;
        }
    });

    if (!isValid) {
        event.preventDefault();
    }
});
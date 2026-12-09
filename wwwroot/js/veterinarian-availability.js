// @ts-nocheck

$(function () {

    const table = $("#availabilityTable");

    function updateRow(row) {

        const clinicClosed =
            row.attr("data-clinic-closed") === "true";

        const checkbox = row.find(".availability-checkbox");
        const timeInputs = row.find(".start-time, .end-time");

        if (clinicClosed) {
            checkbox.prop("checked", false);
            checkbox.prop("disabled", true);
        }

        const isAvailable = checkbox.is(":checked");

        timeInputs.prop("readonly", !isAvailable || clinicClosed);
        row.find(".time-error").text("");
    }

    // Sayfa açıldığında bütün satırların düzenlenmesi
    table.find("tbody tr").each(function () {
        updateRow($(this));
    });

    // Checkbox değiştiğinde ilgili satırın düzenlenmesi
    table.on("change", ".availability-checkbox", function () {
        updateRow($(this).closest("tr"));
    });

    // Form gönderilmeden önce saatlerin kontrol edilmesi
    table.closest("form").on("submit", function (event) {

        let isValid = true;

        table.find("tbody tr").each(function () {

            const row = $(this);

            const isAvailable = row.find(".availability-checkbox")
                .is(":checked");

            const start = row.find(".start-time").val();
            const end = row.find(".end-time").val();

            const clinicOpening = row.attr("data-clinic-opening");
            const clinicClosing = row.attr("data-clinic-closing");

            const error = row.find(".time-error");

            error.text("");

            if (!isAvailable) {
                return;
            }

            if (!start || !end) {
                error.text("Başlangıç ve bitiş saatlerini giriniz.");
                isValid = false;
            }
            else if (start >= end) {
                error.text("Bitiş saati başlangıç saatinden sonra olmalıdır.");
                isValid = false;
            }
            else if (start < clinicOpening || end > clinicClosing) {
                error.text("Müsaitlik saatleri klinik çalışma saatleri içinde olmalıdır.");
                isValid = false;
            }
        });

        if (!isValid) {
            event.preventDefault();
        }
    });
});
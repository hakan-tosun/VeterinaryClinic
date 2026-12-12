// @ts-nocheck

$(document).ready(function () {

    $.validator.addMethod(
        "afterVaccinationDate",
        function (value, element) {

            const vaccinationDate =
                $("#VaccinationDate").val();

            return !value ||
                !vaccinationDate ||
                value > vaccinationDate;
        },
        "Sonraki doz tarihi aşı tarihinden sonra olmalıdır."
    );

    $("#NextDoseDate").rules("add", {
        afterVaccinationDate: true
    });

    $("#VaccinationDate").on("change", function () {

        $("#NextDoseDate").valid();

    });

});
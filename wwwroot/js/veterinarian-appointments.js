// @ts-nocheck

$(document).ready(function () {

    $(".reject-form").on("submit", function (e) {

        const confirmed = confirm(
            "Bu randevuyu reddetmek istediğinizden emin misiniz?"
        );

        if (!confirmed) {
            e.preventDefault();
        }

    });

});
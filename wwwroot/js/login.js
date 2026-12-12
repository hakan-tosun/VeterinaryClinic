// @ts-nocheck

$(document).ready(function () {

    $("#Input_Email").on("keydown", function (e) {

        if (e.key === "ArrowDown") {
            e.preventDefault();
            $("#Input_Password").focus();
        }

    });

    $("#Input_Password").on("keydown", function (e) {

        if (e.key === "ArrowUp") {
            e.preventDefault();
            $("#Input_Email").focus();
        }

    });

});
// @ts-nocheck

$(function () {

    $(".auth-password-toggle").on("click", function () {

        const button = $(this);

        const input = button
            .closest(".auth-password-field")
            .find("input");

        const icon = button.find("i");

        const isHidden = input.attr("type") === "password";

        input.attr(
            "type",
            isHidden ? "text" : "password"
        );

        icon.toggleClass("bi-eye", !isHidden);
        icon.toggleClass("bi-eye-slash", isHidden);

        button.attr(
            "aria-label",
            isHidden ? "Şifreyi gizle" : "Şifreyi göster"
        );

        button.attr("aria-pressed", String(isHidden));
    });
});
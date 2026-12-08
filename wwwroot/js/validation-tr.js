// @ts-nocheck

$.validator.methods.number = function (value, element) {
    return this.optional(element) ||
        /^-?\d+(,\d+)?$/.test(value);
};

$.validator.methods.range = function (value, element, param) {
    var number = Number(value.replace(",", "."));

    return this.optional(element) ||
        (number >= param[0] && number <= param[1]);
};

$.validator.messages.number = "Geçerli bir sayı giriniz.";

$("[data-val-number]").attr(
    "data-val-number", "Geçerli bir sayı giriniz."
);
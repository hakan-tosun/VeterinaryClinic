// @ts-nocheck

$(document).ready(function () {

    let currentRequest = null;

    $("#ServiceId").on("change", function () {

        const serviceId = $(this).val();
        const veterinarianSelect = $("#VeterinarianId");

        if (currentRequest) {
            currentRequest.abort();
        }

        veterinarianSelect.empty();

        if (!serviceId) {
            veterinarianSelect.append(
                new Option("Önce hizmet seçiniz", "")
            );
            return;
        }

        veterinarianSelect.append(
            new Option("Veterinerler yükleniyor...", "")
        );

        currentRequest = $.ajax({
            url: "/Appointments/GetVeterinarians",
            type: "GET",
            data: { serviceId: serviceId },

            success: function (veterinarians) {

                veterinarianSelect.empty();

                if (veterinarians.length === 0) {
                    veterinarianSelect.append(
                        new Option("Uygun veteriner bulunamadı", "")
                    );
                    return;
                }

                veterinarianSelect.append(
                    new Option("Veteriner seçiniz", "")
                );

                $.each(veterinarians, function (index, veterinarian) {
                    veterinarianSelect.append(
                        new Option(veterinarian.name, veterinarian.id)
                    );
                });
            },

            error: function (xhr, status) {

                if (status === "abort") {
                    return;
                }

                veterinarianSelect.empty();

                veterinarianSelect.append(
                    new Option("Veterinerler yüklenemedi", "")
                );
            }
        });
    });
});
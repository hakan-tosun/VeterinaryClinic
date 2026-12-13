// @ts-nocheck

$(document).ready(function () {

    function formatCurrency(value) {
        return Number(value).toLocaleString("tr-TR", {
            minimumFractionDigits: 2,
            maximumFractionDigits: 2
        }) + " ₺";
    }

    $.ajax({

        url: "/api/reports/services",
        type: "GET",
        dataType: "json",

        success: function (reports) {

            let totalAppointments = 0;
            let completedAppointments = 0;
            let totalRevenue = 0;

            const tableBody = $("#reportTableBody");

            tableBody.empty();

            $.each(reports, function (index, report) {

                totalAppointments += report.totalAppointments;
                completedAppointments += report.completedAppointments;
                totalRevenue += report.revenue;

                const row = $("<tr>");

                row.append($("<td>").text(report.serviceName));
                row.append($("<td>").text(report.totalAppointments));
                row.append($("<td>").text(report.completedAppointments));
                row.append($("<td>").text(formatCurrency(report.revenue)));

                tableBody.append(row);

            });

            if (reports.length === 0) {

                tableBody.append(
                    $("<tr>").append(
                        $("<td>")
                            .attr("colspan", 4)
                            .addClass("text-center")
                            .text("Henüz hizmet kaydı bulunmamaktadır.")
                    )
                );

            }

            $("#totalAppointments").text(totalAppointments);
            $("#completedAppointments").text(completedAppointments);
            $("#totalRevenue").text(formatCurrency(totalRevenue));

        },

        error: function () {

            $("#reportError").removeClass("d-none");
            $("#reportTableBody").empty();

        }

    });

});
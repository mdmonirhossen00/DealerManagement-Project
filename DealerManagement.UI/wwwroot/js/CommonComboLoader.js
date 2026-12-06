function LoadCombo(controlId, url, isDefaultRecordRequired = true) {

    $.ajax({
        url: url,
        data: {},
        type: 'get',
        async: false,
        cache: false,
        success: function (res) {
            var data = res;
            $("#" + controlId).empty();
            $("#" + controlId).get(0).options.length = 0;

            if (isDefaultRecordRequired) {
                $("#" + controlId).get(0).options[0] = new Option("----- Select -----", "");
            }
            if (data != null) {
                $.each(data, function (index, item) {
                    var text = item.value !== undefined ? item.value : item.Value;
                    var val = item.name !== undefined ? item.name : item.Name;
                    $("#" + controlId).get(0).options[$("#" + controlId).get(0).options.length] = new Option(text, val);
                });
            }

            var value = $("#" + controlId).attr("data-selected");
            var readonly = $("#" + controlId).attr("data-readonly");
            if (value && value !== "0" && value !== "xx") {
                $("#" + controlId).val(value).change();
            } else {
                $("#" + controlId).val("");
            }

            if (readonly) {
                $("#" + controlId).attr('disabled', true);
            }
        },
        error: function () {
            ShowNotification('Error');
        }
    });
}

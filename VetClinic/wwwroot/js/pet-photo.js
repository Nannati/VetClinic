// Adds a client-side check to the photo field: file type and size.
// The server checks both again (PhotoStorage.cs), because browser checks can be skipped.
$.validator.addMethod("petphoto", function (value, element) {
    const file = element.files[0];
    if (!file) return true; // the photo is optional

    const maxBytes = Number(element.dataset.maxMb) * 1024 * 1024;
    return /\.(jpe?g|png)$/i.test(file.name) && file.size <= maxBytes;
}, "Choose a JPG or PNG photo that is not too large.");

$(function () {
    $("#Photo").rules("add", { petphoto: true });

    // Check right after a file is chosen, without waiting for Save.
    $("#Photo").on("change", function () { $(this).valid(); });
});

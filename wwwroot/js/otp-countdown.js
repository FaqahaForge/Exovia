
document.addEventListener("DOMContentLoaded", function () {

    const countdownElement = document.getElementById("otpCountdown");
    const resendSection = document.getElementById("resendSection");

    if (!countdownElement || !resendSection) {
        return;
    }

    let remainingSeconds = parseInt(
        countdownElement.getAttribute("data-seconds") || "0",
        10
    );

    function updateCountdown() {

        if (remainingSeconds <= 0) {

            countdownElement.textContent = "00:00";
            countdownElement.style.color = "red";

            resendSection.style.display = "block";

            return;
        }

        const minutes = Math.floor(remainingSeconds / 60);
        const seconds = remainingSeconds % 60;

        countdownElement.textContent =
            String(minutes).padStart(2, "0") + ":" +
            String(seconds).padStart(2, "0");

        remainingSeconds--;

        setTimeout(updateCountdown, 1000);
    }

    updateCountdown();

});

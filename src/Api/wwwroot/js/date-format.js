export function formatLocalDateTime(value) {
    const date = value instanceof Date || typeof value === "string" ? new Date(value) : new Date(Number.NaN);
    if (Number.isNaN(date.getTime())) {
        return "";
    }

    const day = pad(date.getDate());
    const month = pad(date.getMonth() + 1);
    const year = date.getFullYear();
    const hours = pad(date.getHours());
    const minutes = pad(date.getMinutes());

    return `${day}.${month}.${year}. ${hours}:${minutes}`;
}

function pad(number) {
    return String(number).padStart(2, "0");
}

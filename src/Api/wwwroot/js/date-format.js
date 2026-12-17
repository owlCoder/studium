export function formatLocalDateTime(value, includeSeconds = false) {
    const date = value instanceof Date ? value : new Date(value);
    if (value === null || value === undefined || value === "" || Number.isNaN(date.getTime())) {
        return "";
    }

    const day = pad(date.getDate());
    const month = pad(date.getMonth() + 1);
    const year = date.getFullYear();
    const hours = pad(date.getHours());
    const minutes = pad(date.getMinutes());

    const seconds = includeSeconds ? `:${pad(date.getSeconds())}` : "";
    return `${day}.${month}.${year}. ${hours}:${minutes}${seconds}`;
}

function pad(number) {
    return String(number).padStart(2, "0");
}

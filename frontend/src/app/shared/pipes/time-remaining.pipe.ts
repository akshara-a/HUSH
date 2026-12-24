import { Pipe, PipeTransform } from '@angular/core';

@Pipe({
  name: 'timeRemaining',
  standalone: true
})
export class TimeRemainingPipe implements PipeTransform {
  transform(expiresAtUtc: string | null | undefined): string {
    if (!expiresAtUtc) return '';
    const expiresMs = new Date(expiresAtUtc).getTime();
    const diffMs = expiresMs - Date.now();

    if (diffMs <= 0) {
      return 'Fading now';
    }

    const totalMinutes = Math.floor(diffMs / 60_000);
    const hours = Math.floor(totalMinutes / 60);
    const minutes = totalMinutes % 60;

    if (hours >= 24) {
      const days = Math.floor(hours / 24);
      const remHours = hours % 24;
      return remHours > 0 ? `${days}d ${remHours}h left` : `${days}d left`;
    }

    if (hours >= 1) {
      return minutes > 0 ? `${hours}h ${minutes}m left` : `${hours}h left`;
    }

    return minutes <= 1 ? 'Less than a minute left' : `${minutes}m left`;
  }
}

@Pipe({
  name: 'relativeTime',
  standalone: true
})
export class RelativeTimePipe implements PipeTransform {
  transform(isoDate: string | null | undefined): string {
    if (!isoDate) return '';
    const createdMs = new Date(isoDate).getTime();
    const diffMs = Date.now() - createdMs;
    const minutes = Math.floor(diffMs / 60_000);

    if (minutes < 1) return 'Just now';
    if (minutes < 60) return `${minutes} min ago`;

    const hours = Math.floor(minutes / 60);
    if (hours === 1) return '1 hour ago';
    if (hours < 24) return `${hours} hours ago`;

    const days = Math.floor(hours / 24);
    return days === 1 ? 'Yesterday' : `${days} days ago`;
  }
}

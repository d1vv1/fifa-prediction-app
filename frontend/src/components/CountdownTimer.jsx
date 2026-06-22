import { useEffect, useState } from 'react';

export default function CountdownTimer({ targetDate, onLock }) {
  const [timeLeft, setTimeLeft] = useState(calculateTimeLeft());

  function calculateTimeLeft() {
    const difference = +new Date(targetDate) - +new Date();
    if (difference <= 0) return null;

    return {
      days: Math.floor(difference / (1000 * 60 * 60 * 24)),
      hours: Math.floor((difference / (1000 * 60 * 60)) % 24),
      minutes: Math.floor((difference / 1000 / 60) % 60),
      seconds: Math.floor((difference / 1000) % 60),
      totalSeconds: Math.floor(difference / 1000),
    };
  }

  useEffect(() => {
    const timer = setInterval(() => {
      const remaining = calculateTimeLeft();
      setTimeLeft(remaining);

      if (remaining === null) {
        clearInterval(timer);
        if (onLock) onLock();
      }
    }, 1000);

    return () => clearInterval(timer);
  }, [targetDate, onLock]);

  if (!timeLeft) {
    return (
      <span className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-xs font-bold bg-danger/10 text-danger border border-danger/20">
        🔒 LOCKED
      </span>
    );
  }

  const { days, hours, minutes, seconds, totalSeconds } = timeLeft;

  // Highlights Red if less than 1 hour, Gold if less than 24 hours
  let badgeColor = 'bg-primary/10 text-text border-primary/20';
  let prefix = '⏳ ';

  if (totalSeconds < 3600) {
    badgeColor = 'bg-danger/15 text-danger border-danger/30 pulse-danger font-extrabold';
    prefix = '🚨 ';
  } else if (totalSeconds < 86400) {
    badgeColor = 'bg-accent/15 text-accent border-accent/30';
    prefix = '⚡ ';
  }

  return (
    <span className={`inline-flex items-center gap-1 px-3 py-1 rounded-full text-xs font-semibold border ${badgeColor}`}>
      <span>{prefix}</span>
      <span>
        {days > 0 && `${days}d `}
        {hours > 0 && `${hours}h `}
        {minutes > 0 && `${minutes}m `}
        {seconds}s
      </span>
    </span>
  );
}

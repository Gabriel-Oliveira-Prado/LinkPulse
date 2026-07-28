import Swal from 'sweetalert2';

const defaultConfirmColor = '#1E3A5F';
const defaultDangerColor = '#B3402F';

export const showAlert = ({ title, text, icon = 'info', confirmButtonText = 'OK' }) => {
  return Swal.fire({
    title,
    text,
    icon,
    confirmButtonText,
    confirmButtonColor: defaultConfirmColor
  });
};

export const showConfirm = ({
  title,
  text,
  icon = 'warning',
  confirmButtonText = 'Sim, continuar',
  cancelButtonText = 'Cancelar',
  isDanger = true
}) => {
  return Swal.fire({
    title,
    text,
    icon,
    showCancelButton: true,
    confirmButtonText,
    cancelButtonText,
    confirmButtonColor: isDanger ? defaultDangerColor : defaultConfirmColor,
    cancelButtonColor: '#5B6472'
  });
};

export const showToast = ({ title, icon = 'success' }) => {
  return Swal.fire({
    toast: true,
    position: 'bottom-start',
    showConfirmButton: false,
    timer: 2500,
    timerProgressBar: true,
    icon,
    title
  });
};
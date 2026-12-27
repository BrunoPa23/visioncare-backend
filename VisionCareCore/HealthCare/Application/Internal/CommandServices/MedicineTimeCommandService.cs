using VisionCareCore.HealthCare.Domain.Model.Commands;
using VisionCareCore.HealthCare.Domain.Model.Entities;
using VisionCareCore.HealthCare.Domain.Repositories;
using VisionCareCore.HealthCare.Domain.Services;
using VisionCareCore.Shared.Domain.Repositories;

namespace VisionCareCore.HealthCare.Application.Internal.CommandServices
{
    public class MedicineTimeCommandService : IMedicineTimeCommandService
    {
        private readonly IMedicineTimeRepository _repository;
        private readonly IUnitOfWork _unitOfWork;

        public MedicineTimeCommandService(IMedicineTimeRepository repository, IUnitOfWork unitOfWork)
        {
            _repository = repository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> Handle(CreateMedicineTimeCommand command)
        {
            var entity = NewMedicineTime(command.MedicineId, command);

            await _repository.AddAsync(entity);
            await _unitOfWork.CompleteAsync();

            return entity.Id;
        }

        // Se borra y se crea con un solo guardado: si algo falla, quedan los horarios anteriores
        public async Task Handle(ReplaceMedicineTimesCommand command)
        {
            foreach (var existing in await _repository.GetByMedicineIdAsync(command.MedicineId))
            {
                _repository.Remove(existing);
            }

            foreach (var item in command.MedicineTimes)
            {
                await _repository.AddAsync(NewMedicineTime(command.MedicineId, item));
            }

            await _unitOfWork.CompleteAsync();
        }

        private static MedicineTime NewMedicineTime(Guid medicineId, CreateMedicineTimeCommand command) => new()
        {
            Id = Guid.NewGuid(),
            MedicineId = medicineId,
            TypeRemember = command.TypeRemember,
            Day = command.Day,
            Foods = command.Foods,
            SpecificTime = command.SpecificTime,
            Interval = command.Interval
        };

        public async Task SoftDelete(Guid id)
        {
            var item = await _repository.FindByIdAsync(id);
            if (item == null) throw new Exception("MedicineTime not found");

            // Lógica de borrado real si ya no usas IsDeleted
            _repository.Remove(item);
            await _unitOfWork.CompleteAsync();
        }
    }
}